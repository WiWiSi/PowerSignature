import { useEffect, useMemo, useState } from "react";
import {
    Alert,
    Button,
    Card,
    Col,
    Descriptions,
    Empty,
    Form,
    List,
    Row,
    Statistic,
    Tag,
    Typography,
    message,
    theme,
} from "antd";
import {
    CheckCircleOutlined,
    LinkOutlined,
    RadarChartOutlined,
    WarningOutlined,
    WifiOutlined,
} from "@ant-design/icons";
import { isAxiosError } from "axios";
import { motion } from "framer-motion";
import {useMutation, useQuery, useQueryClient} from "@tanstack/react-query";
import {
    addMachine,
    addBinding,
    changeBinding,
    endBinding,
    createMachineType,
    getEquipmentRegister,
    getListWorkshopSection,
    getMachineType,
    getWaitingMachine,
    getWaitingControllers,
    mapEquipmentRegister,
    mapWaitingControllers,
    type ControllerItem,
    type EquipmentItem,
    updateMachine,
} from "@/features/devices/api";
import { BindingModal } from "@/features/devices/ui/components/BindingModal";
import { ControllerModal } from "@/features/devices/ui/components/ControllerModal";
import { EquipmentModal } from "@/features/devices/ui/components/EquipmentModal";
import { EquipmentTable } from "@/features/devices/ui/components/EquipmentTable";
import {
    controllerStatusMeta,
    DEFAULT_EQUIPMENT_PAGE_SIZE,
    LOAD_MACHINE_TYPES_WARNING_TEXT,
    LOAD_REGISTER_ERROR_TEXT,
    LOAD_WAITING_CONTROLLERS_WARNING_TEXT,
    LOAD_WORKSHOPS_WARNING_TEXT,
    WORKSHOP_SECTION_SEPARATOR,
} from "@/features/devices/ui/lib/constants";
import { buildMachineTypeFallbackOptions, formatDateTime, mapMachineTypeOptions } from "@/features/devices/ui/lib/mappers";
import { buildWorkshopFallbackTree, mapWorkshopTreeData, parseWorkshopSelection } from "@/features/devices/ui/lib/tree";
import type {
    BindingFormValues,
    ControllerFormValues,
    EquipmentColumnFilters,
    EquipmentFormValues,
    EquipmentTypeOption,
    WorkshopTreeNode,
} from "@/features/devices/ui/types";
import { devicesQueryKeys } from "@/features/devices/queryKeys";
import "./DevicesForm.css";

const { Text, Title } = Typography;

const pageTransition = {
    duration: 0.55,
    ease: [0.22, 1, 0.36, 1] as const,
};

type BackendMutationResponse = {
    success?: boolean;
    message?: string;
};

const getDevicesErrorMessage = (error: unknown, fallbackMessage: string) => {
    if (!isAxiosError(error)) return fallbackMessage;

    return (error.response?.data as BackendMutationResponse | undefined)?.message || fallbackMessage;
};

const parseWorkshopAndSection = (item: EquipmentItem) => {
    const workshop = (item.workshopName ?? item.shop ?? "").trim();
    const section = item.sectionName?.trim() ?? null;

    if (section) return { workshop, section };

    if (!item.workshopName && item.shop.includes(" - ")) {
        const [legacyWorkshop, ...rest] = item.shop.split(" - ").map((part) => part.trim()).filter(Boolean);
        const legacySection = rest.join(" - ");
        if (legacyWorkshop && legacySection) {
            return { workshop: legacyWorkshop, section: legacySection };
        }
    }

    return { workshop, section: null as string | null };
};

const matchesShopFilter = (item: EquipmentItem, selectedFilters: string[]) => {
    if (!selectedFilters.length) return true;

    const { workshop, section } = parseWorkshopAndSection(item);

    return selectedFilters.some((filterValue) => {
        if (filterValue.startsWith("shop:")) {
            const selectedWorkshop = filterValue.slice("shop:".length);
            return workshop === selectedWorkshop;
        }

        if (filterValue.startsWith("section:")) {
            const payload = filterValue.slice("section:".length);
            const separatorIndex = payload.indexOf("::");
            if (separatorIndex < 0) return false;

            const selectedWorkshop = payload.slice(0, separatorIndex);
            const selectedSection = payload.slice(separatorIndex + 2);
            return workshop === selectedWorkshop && (section ?? "") === selectedSection;
        }

        // Backward compatibility for old flat filter values.
        return item.shop === filterValue || workshop === filterValue;
    });
};

export function DevicesForm() {
    const [equipment, setEquipment] = useState<EquipmentItem[]>([]);
    const [controllers, setControllers] = useState<ControllerItem[]>([]);
    const [equipmentModalOpen, setEquipmentModalOpen] = useState(false);
    const [editingEquipment, setEditingEquipment] = useState<EquipmentItem | null>(null);
    const [controllerModalOpen, setControllerModalOpen] = useState(false);
    const [bindingModalOpen, setBindingModalOpen] = useState(false);
    const [equipmentColumnFilters, setEquipmentColumnFilters] = useState<EquipmentColumnFilters>({
        status: [],
        shop: [],
        type: [],
        controllerBinding: [],
    });
    const [equipmentPage, setEquipmentPage] = useState(1);
    const [equipmentPageSize, setEquipmentPageSize] = useState(DEFAULT_EQUIPMENT_PAGE_SIZE);
    const [workshopTreeData, setWorkshopTreeData] = useState<WorkshopTreeNode[]>([]);
    const [workshopLoading, setWorkshopLoading] = useState(false);
    const [initialBindingControllerId, setInitialBindingControllerId] = useState<string | null>(null);
    const [initialBindingId, setInitialBindingId] = useState<string | null>(null);
    const [initialBindingMachineId, setInitialBindingMachineId] = useState<string | null>(null);
    const [bindingFromWaitingCard, setBindingFromWaitingCard] = useState(false);
    const [machineTypeError, setMachineTypeError] = useState<string | null>(null);
    const [workshopError, setWorkshopError] = useState<string | null>(null);
    const [waitingControllersError, setWaitingControllersError] = useState<string | null>(null);

    const [equipmentForm] = Form.useForm<EquipmentFormValues>();
    const [controllerForm] = Form.useForm<ControllerFormValues>();
    const [bindingForm] = Form.useForm<BindingFormValues>();

    const {
        data: equipmentRegister = [],
        isPending: equipmentLoading,
        error: equipmentLoadError,
    } = useQuery({
        queryKey: devicesQueryKeys.register(),
        queryFn: getEquipmentRegister,
    });

    const mappedEquipmentRegister = useMemo(() => mapEquipmentRegister(equipmentRegister), [equipmentRegister]);
    const tableError = equipmentLoadError ? LOAD_REGISTER_ERROR_TEXT : null;
    const {
        data: machineTypes = [],
        isPending: machineTypesLoading,
        error: machineTypesLoadError,
    } = useQuery({
        queryKey: devicesQueryKeys.machineTypes(),
        queryFn: getMachineType,
    });
    const queryClient = useQueryClient();

    const createMachineTypeMutation = useMutation({
        mutationFn: (name: string) => createMachineType({ TypeName: name.trim() }),
        onSuccess: async () => {
            await queryClient.invalidateQueries({ queryKey: devicesQueryKeys.machineTypes() });
            message.success("Тип добавлен");
        },
        onError: () => message.error("Не удалось добавить тип"),
    });
    const addBindingMutation = useMutation({
        mutationFn: addBinding,
        onError: (error) => message.error(getDevicesErrorMessage(error, "Не удалось привязать контроллер")),
    });
    const addMachineMutation = useMutation({
        mutationFn: addMachine,
        onError: (error) => message.error(getDevicesErrorMessage(error, "Не удалось добавить оборудование")),
    });
    const updateMachineMutation = useMutation({
        mutationFn: ({ machineId, payload }: { machineId: string; payload: Parameters<typeof updateMachine>[1] }) =>
            updateMachine(machineId, payload),
        onError: (error) => message.error(getDevicesErrorMessage(error, "Не удалось сохранить оборудование")),
    });
    const changeBindingMutation = useMutation({
        mutationFn: changeBinding,
        onError: (error) => message.error(getDevicesErrorMessage(error, "Не удалось сменить привязку")),
    });
    const endBindingMutation = useMutation({
        mutationFn: endBinding,
        onError: (error) => message.error(getDevicesErrorMessage(error, "Не удалось отвязать контроллер")),
    });

    const handleCreateMachineType = async (name: string) => {
        await createMachineTypeMutation.mutateAsync(name);
    };

    useEffect(() => {
        let cancelled = false;

        const load = async () => {
            try {
                if (equipmentLoading) return;
                if (equipmentLoadError) {
                    setEquipment([]);
                    setControllers([]);
                    return;
                }

                setWorkshopLoading(true);
                setMachineTypeError(null);
                setWorkshopError(null);
                setWaitingControllersError(null);

                const [waitingControllersResult, workshopsResult] = await Promise.allSettled([
                    getWaitingControllers(),
                    getListWorkshopSection(),
                ]);

                const mapped = mappedEquipmentRegister;
                const mergedControllers = new Map(mapped.controllers.map((controller) => [controller.id, controller]));

                if (waitingControllersResult.status === "fulfilled") {
                    const waitingControllers = mapWaitingControllers(waitingControllersResult.value);
                    for (const controller of waitingControllers) {
                        if (!mergedControllers.has(controller.id)) {
                            mergedControllers.set(controller.id, controller);
                        }
                    }
                } else if (!cancelled) {
                    setWaitingControllersError(LOAD_WAITING_CONTROLLERS_WARNING_TEXT);
                }

                if (!cancelled) {
                    setEquipment(mapped.equipment);
                    setControllers(Array.from(mergedControllers.values()));
                }

                if (workshopsResult.status === "fulfilled") {
                    if (!cancelled) {
                        try {
                            setWorkshopTreeData(mapWorkshopTreeData(workshopsResult.value));
                        } catch {
                            setWorkshopTreeData(buildWorkshopFallbackTree(mapped.equipment));
                            setWorkshopError(LOAD_WORKSHOPS_WARNING_TEXT);
                        }
                    }
                } else if (!cancelled) {
                    setWorkshopTreeData(buildWorkshopFallbackTree(mapped.equipment));
                    setWorkshopError(LOAD_WORKSHOPS_WARNING_TEXT);
                }

            } catch (error) {
                if (!cancelled) console.error("[DevicesForm] load failed", error);
            } finally {
                if (!cancelled) {
                    setWorkshopLoading(false);
                }
            }
        };

        void load();
        return () => {
            cancelled = true;
        };
    }, [equipmentLoadError, equipmentLoading, mappedEquipmentRegister]);

    useEffect(() => {
        if (machineTypeError) message.warning(machineTypeError);
    }, [machineTypeError]);

    const machineTypeData = useMemo<{ options: EquipmentTypeOption[]; mappingFailed: boolean }>(() => {
        if (machineTypes.length) {
            try {
                const mappedOptions = mapMachineTypeOptions(machineTypes);
                if (mappedOptions.length) {
                    return { options: mappedOptions, mappingFailed: false };
                }
                return { options: buildMachineTypeFallbackOptions(equipment), mappingFailed: true };
            } catch {
                return { options: buildMachineTypeFallbackOptions(equipment), mappingFailed: true };
            }
        }

        return { options: buildMachineTypeFallbackOptions(equipment), mappingFailed: false };
    }, [equipment, machineTypes]);

    useEffect(() => {
        if (!machineTypesLoading && (machineTypesLoadError || machineTypeData.mappingFailed)) {
            setMachineTypeError(LOAD_MACHINE_TYPES_WARNING_TEXT);
        }
    }, [machineTypeData.mappingFailed, machineTypesLoadError, machineTypesLoading]);

    useEffect(() => {
        if (workshopError) message.warning(workshopError);
    }, [workshopError]);

    useEffect(() => {
        if (waitingControllersError) message.warning(waitingControllersError);
    }, [waitingControllersError]);

    const {
        token: { colorBgContainer, colorBorderSecondary, colorPrimary, colorTextSecondary },
    } = theme.useToken();

    const controllerMap = useMemo(
        () => new Map(controllers.map((controller) => [controller.id, controller])),
        [controllers]
    );

    const unassignedControllers = useMemo(
        () => controllers.filter((controller) => !controller.attachedEquipmentId),
        [controllers]
    );

    const equipmentWithoutController = useMemo(
        () => equipment.filter((item) => !item.controllerId),
        [equipment]
    );

    const filteredEquipment = useMemo(
        () =>
            equipment.filter((item) => {
                if (equipmentColumnFilters.status.length && !equipmentColumnFilters.status.includes(item.status)) return false;
                if (!matchesShopFilter(item, equipmentColumnFilters.shop)) return false;
                if (equipmentColumnFilters.type.length && !equipmentColumnFilters.type.includes(item.type)) return false;
                if (equipmentColumnFilters.controllerBinding.length) {
                    const binding = item.controllerId ? "bound" : "unbound";
                    if (!equipmentColumnFilters.controllerBinding.includes(binding)) return false;
                }
                return true;
            }),
        [equipment, equipmentColumnFilters]
    );

    useEffect(() => {
        setEquipmentPage(1);
    }, [equipmentColumnFilters]);

    useEffect(() => {
        const maxPage = Math.max(1, Math.ceil(filteredEquipment.length / equipmentPageSize));
        if (equipmentPage > maxPage) setEquipmentPage(maxPage);
    }, [equipmentPage, equipmentPageSize, filteredEquipment.length]);

    const pagedEquipment = useMemo(() => {
        const start = (equipmentPage - 1) * equipmentPageSize;
        return filteredEquipment.slice(start, start + equipmentPageSize);
    }, [equipmentPage, equipmentPageSize, filteredEquipment]);

    const machineTypeOptions = machineTypeData.options;

    const workshopTreeOptions = workshopTreeData;

    const metrics = useMemo(() => {
        const onlineControllers = controllers.filter((controller) => controller.status === "online").length;
        const waitingControllers = unassignedControllers.length;
        const alerts = equipment.filter((item) => item.status !== "online").length;

        return [
            {
                key: "equipment",
                title: "Станки и агрегаты",
                value: equipment.length,
                suffix: "ед.",
                icon: <RadarChartOutlined />,
                accent: "#eff6ff",
                color: "#2563eb",
            },
            {
                key: "controllers",
                title: "Контроллеры в сети",
                value: onlineControllers,
                suffix: "шт.",
                icon: <WifiOutlined />,
                accent: "#ecfdf3",
                color: "#16a34a",
            },
            {
                key: "waiting",
                title: "Ждут привязки",
                value: waitingControllers,
                suffix: "шт.",
                icon: <LinkOutlined />,
                accent: "#fff7ed",
                color: "#ea580c",
            },
            {
                key: "alerts",
                title: "Требуют внимания",
                value: alerts,
                suffix: "ед.",
                icon: <WarningOutlined />,
                accent: "#fef2f2",
                color: "#dc2626",
            },
        ];
    }, [controllers, equipment, unassignedControllers]);

    const closeEquipmentModal = () => {
        equipmentForm.resetFields();
        setEditingEquipment(null);
        setEquipmentModalOpen(false);
    };

    const handleOpenCreateEquipmentModal = () => {
        setEditingEquipment(null);
        equipmentForm.resetFields();
        setEquipmentModalOpen(true);
    };

    const handleOpenEditEquipmentModal = (record: EquipmentItem) => {
        const selectedType =
            machineTypeOptions.find((option) => option.machineTypeId === record.machineTypeId) ??
            machineTypeOptions.find((option) => option.typeName === record.type);
        const workshopSelection = parseWorkshopAndSection(record);

        setEditingEquipment(record);
        equipmentForm.setFieldsValue({
            name: record.name,
            inventoryNumber: record.inventoryNumber ?? "",
            typeId: selectedType?.value,
            workshopSection:
                workshopSelection.workshop && workshopSelection.section
                    ? `${workshopSelection.workshop}${WORKSHOP_SECTION_SEPARATOR}${workshopSelection.section}`
                    : undefined,
        });
        setEquipmentModalOpen(true);
    };

    const handleSubmitEquipment = async () => {
        const values = await equipmentForm.validateFields();
        const selectedMachineType = machineTypeOptions.find((option) => option.value === values.typeId);
        const workshopSelection = parseWorkshopSelection(values.workshopSection);

        if (editingEquipment) {
            const typeId = Number(values.typeId);
            if (!Number.isFinite(typeId)) {
                message.error("Для редактирования выберите тип из списка");
                return;
            }

            const result = await updateMachineMutation.mutateAsync({
                machineId: editingEquipment.id,
                payload: {
                    workshopName: workshopSelection.workshopName,
                    sectionName: workshopSelection.sectionName,
                    inventoryNumber: values.inventoryNumber,
                    name: values.name,
                    type: typeId,
                },
            });

            if (!result.success) {
                message.error(result.message || "Не удалось сохранить оборудование");
                return;
            }
        } else {
            const result = await addMachineMutation.mutateAsync({
                PName: values.name,
                PInventoryName: values.inventoryNumber,
                PTypeName: selectedMachineType?.typeName ?? values.typeId,
                PWorkshopName: workshopSelection.workshopName,
                PSectionName: workshopSelection.sectionName,
            });

            if (!result.success) {
                message.error(result.message || "Не удалось добавить оборудование");
                return;
            }
        }

        await Promise.all([
            queryClient.invalidateQueries({ queryKey: devicesQueryKeys.register() }),
            queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingMachines() }),
        ]);

        closeEquipmentModal();
        message.success(editingEquipment ? "Оборудование обновлено" : "Оборудование добавлено");
    };

    const handleAddController = async () => {
        const values = await controllerForm.validateFields();
        const controllerId = `ctrl-${crypto.randomUUID().slice(0, 8)}`;

        setControllers((current) => [
            {
                id: controllerId,
                name: values.name,
                ip: values.ip,
                firmware: values.firmware,
                status: "waiting",
                lastSignalAt: new Date().toISOString(),
            },
            ...current,
        ]);

        controllerForm.resetFields();
        setControllerModalOpen(false);
        message.success("Контроллер добавлен в список ожидания");
    };

    const handleBindController = async () => {
        const values = await bindingForm.validateFields();
        const isChangeBinding = !bindingFromWaitingCard && Boolean(initialBindingId);

        if (isChangeBinding && initialBindingId) {
            const machineId = initialBindingMachineId ?? values.equipmentId;
            if (!machineId) {
                message.error("Не удалось определить станок для смены привязки");
                return;
            }

            await changeBindingMutation.mutateAsync({
                PId: initialBindingId,
                PMachineId: machineId,
                PMicrocontrollerId: values.controllerId,
            });

            await Promise.all([
                queryClient.invalidateQueries({ queryKey: devicesQueryKeys.register() }),
                queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingController() }),
                queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingMachines() }),
            ]);

            bindingForm.resetFields();
            setInitialBindingControllerId(null);
            setInitialBindingId(null);
            setInitialBindingMachineId(null);
            setBindingFromWaitingCard(false);
            setBindingModalOpen(false);
            message.success("Привязка обновлена");
            return;
        }

        if (bindingFromWaitingCard || !initialBindingId) {
            const machineId = bindingFromWaitingCard ? values.equipmentId : (initialBindingMachineId ?? values.equipmentId);
            if (!machineId) {
                message.error("Не удалось определить станок для привязки");
                return;
            }

            await addBindingMutation.mutateAsync({
                PMachineId: machineId,
                PMicrocontrollerId: values.controllerId,
            });

            await Promise.all([
                queryClient.invalidateQueries({ queryKey: devicesQueryKeys.register() }),
                queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingController() }),
                queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingMachines() }),
            ]);

            bindingForm.resetFields();
            setInitialBindingControllerId(null);
            setInitialBindingId(null);
            setInitialBindingMachineId(null);
            setBindingFromWaitingCard(false);
            setBindingModalOpen(false);
            message.success("Контроллер прикреплён к оборудованию");
            return;
        }
    };

    const handleBindControllerFromRow = (record: EquipmentItem) => {
        setBindingFromWaitingCard(false);
        setInitialBindingControllerId(record.controllerId ?? null);
        setInitialBindingId(record.bindingId ?? null);
        setInitialBindingMachineId(record.id);
        bindingForm.setFieldsValue({
            equipmentId: record.id,
            controllerId: record.controllerId,
        });
        setBindingModalOpen(true);
    };

    const handleUnbindControllerFromRow = async (record: EquipmentItem) => {
        if (!record.bindingId) {
            message.warning("Для этой строки нет активной привязки");
            return;
        }

        const result = await endBindingMutation.mutateAsync(record.bindingId);
        if (!result.success) {
            message.error(result.message || "Не удалось отвязать контроллер");
            return;
        }

        await Promise.all([
            queryClient.invalidateQueries({ queryKey: devicesQueryKeys.register() }),
            queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingController() }),
            queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingMachines() }),
        ]);

        message.success(result.message || "Выполнено");
    };

    const handleOpenBindingFromWaitingCard = () => {
        setBindingFromWaitingCard(true);
        setInitialBindingControllerId(null);
        setInitialBindingId(null);
        setInitialBindingMachineId(null);
        bindingForm.resetFields();
        setBindingModalOpen(true);
    };

    // const equipmentBindingOptions = useMemo(
    //     () =>
    //         equipment.map((item) => ({
    //             value: item.id,
    //             label: `${item.shop} - ${item.name}`,
    //         })),
    //     [equipment]
    // );
    const { data: waitingMachines = [] } = useQuery({
        queryKey: devicesQueryKeys.waitingMachines(),
        queryFn: getWaitingMachine,
    });
    const equipmentBindingOptions = waitingMachines.map((m) => ({
        value: m.id,
        label: m.name,
    }));

    const { data: waitingController = [] } = useQuery({
        queryKey: devicesQueryKeys.waitingController(),
        queryFn: getWaitingControllers,
    });
    const selectedControllerId = Form.useWatch("controllerId", bindingForm);
    const controllerBindingOptions = useMemo(() => {
        const optionsMap = new Map<string, { value: string; label: string }>();

        for (const item of waitingController) {
            optionsMap.set(item.id, {
                value: item.id,
                label: `${item.microName ?? "n/a"} - ${item.microIp ?? "-"}`,
            });
        }

        const pinnedControllerIds = [initialBindingControllerId, selectedControllerId].filter(
            (id): id is string => Boolean(id)
        );

        for (const controllerId of pinnedControllerIds) {
            if (optionsMap.has(controllerId)) continue;

            const controller = controllerMap.get(controllerId);
            optionsMap.set(controllerId, {
                value: controllerId,
                label: controller ? `${controller.name} - ${controller.ip}` : controllerId,
            });
        }

        return Array.from(optionsMap.values());
    }, [controllerMap, initialBindingControllerId, selectedControllerId, waitingController]);

    // const controllerBindingOptions = useMemo(
    //     () =>
    //         controllers.map((controller) => ({
    //             value: controller.id,
    //             label: `${controller.name} - ${controller.ip}`,
    //         })),
    //     [controllers]
    // );

    return (
        <>
            <motion.div
                className="devices-form"
                initial={{ opacity: 0, y: 22 }}
                animate={{ opacity: 1, y: 0 }}
                transition={pageTransition}
            >
                <Row className="devices-form__metrics-row" gutter={[20, 20]}>
                    {metrics.map((metric, index) => (
                        <Col xs={24} sm={12} xl={6} key={metric.key}>
                            <motion.div
                                initial={{ opacity: 0, y: 14, scale: 0.98 }}
                                animate={{ opacity: 1, y: 0, scale: 1 }}
                                transition={{ ...pageTransition, delay: 0.1 + index * 0.07 }}
                                style={{ height: "100%" }}
                            >
                                <Card
                                    variant="borderless"
                                    style={{
                                        borderRadius: 24,
                                        boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)",
                                        height: "100%",
                                    }}
                                    styles={{ body: { padding: 22 } }}
                                >
                                    <div
                                        style={{
                                            display: "flex",
                                            justifyContent: "space-between",
                                            gap: 16,
                                            alignItems: "flex-start",
                                        }}
                                    >
                                        <div>
                                            <Text type="secondary">{metric.title}</Text>
                                            <div style={{ marginTop: 14 }}>
                                                <Statistic value={metric.value} suffix={metric.suffix} />
                                            </div>
                                        </div>

                                        <div
                                            style={{
                                                width: 52,
                                                height: 52,
                                                display: "grid",
                                                placeItems: "center",
                                                borderRadius: 18,
                                                background: metric.accent,
                                                color: metric.color,
                                                fontSize: 20,
                                                flexShrink: 0,
                                            }}
                                        >
                                            {metric.icon}
                                        </div>
                                    </div>
                                </Card>
                            </motion.div>
                        </Col>
                    ))}
                </Row>

                <Row className="devices-form__main-row" gutter={[20, 20]}>
                    <Col xs={24} xl={16} className="devices-form__main-col">
                        <motion.div
                            className="devices-form__panel-motion"
                            initial={{ opacity: 0, x: -18 }}
                            animate={{ opacity: 1, x: 0 }}
                            transition={{ ...pageTransition, delay: 0.22 }}
                        >
                            <EquipmentTable
                                loading={equipmentLoading}
                                error={tableError}
                                equipment={equipment}
                                pagedEquipment={pagedEquipment}
                                filteredEquipmentTotal={filteredEquipment.length}
                                equipmentPage={equipmentPage}
                                equipmentPageSize={equipmentPageSize}
                                equipmentColumnFilters={equipmentColumnFilters}
                                controllerMap={controllerMap}
                                hasAvailableControllers={unassignedControllers.length > 0}
                                onFiltersChange={setEquipmentColumnFilters}
                                onPageChange={(nextPage, nextPageSize) => {
                                    setEquipmentPage(nextPage);
                                    setEquipmentPageSize(nextPageSize);
                                }}
                                onOpenEquipmentModal={handleOpenCreateEquipmentModal}
                                onOpenControllerModal={() => setControllerModalOpen(true)}
                                onEditEquipment={handleOpenEditEquipmentModal}
                                onBindControllerFromRow={handleBindControllerFromRow}
                                onUnbindControllerFromRow={handleUnbindControllerFromRow}
                                colorTextSecondary={colorTextSecondary}
                            />
                        </motion.div>
                    </Col>

                    <Col xs={24} xl={8} className="devices-form__main-col">
                        <motion.div
                            className="devices-form__panel-motion"
                            initial={{ opacity: 0, x: 18 }}
                            animate={{ opacity: 1, x: 0 }}
                            transition={{ ...pageTransition, delay: 0.28 }}
                        >
                            <div className="devices-form__right-stack">
                                <Card
                                    variant="borderless"
                                    style={{
                                        borderRadius: 24,
                                        boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)",
                                        height: 320,
                                        display: "flex",
                                        overflow: "hidden",
                                    }}
                                    styles={{
                                        body: {
                                            padding: 24,
                                            display: "flex",
                                            flexDirection: "column",
                                            minHeight: 0,
                                            width: "100%",
                                        },
                                    }}
                                >
                                    <div
                                        style={{
                                            display: "flex",
                                            justifyContent: "space-between",
                                            alignItems: "flex-start",
                                            gap: 12,
                                            marginBottom: 16,
                                        }}
                                    >
                                        <div>
                                            <Title level={4} style={{ margin: 0 }}>
                                                Контроллеры в ожидании
                                            </Title>
                                            <Text style={{ color: colorTextSecondary }}>
                                                Обнаружены в сети, но ещё не привязаны к станку.
                                            </Text>
                                        </div>

                                        <Button
                                            type="primary"
                                            ghost icon={<LinkOutlined />}
                                            onClick={handleOpenBindingFromWaitingCard}
                                            disabled={unassignedControllers.length === 0}
                                        >
                                            Привязать
                                        </Button>
                                    </div>

                                    <div
                                        style={{
                                            flex: 1,
                                            minHeight: 0,
                                            overflowY: unassignedControllers.length > 1 ? "auto" : "hidden",
                                            paddingRight: unassignedControllers.length > 1 ? 4 : 0,
                                        }}
                                    >
                                        {unassignedControllers.length === 0 ? (
                                            <Empty
                                                image={Empty.PRESENTED_IMAGE_SIMPLE}
                                                description="Все контроллеры распределены"
                                            />
                                        ) : (
                                            <List
                                                dataSource={unassignedControllers}
                                                renderItem={(controller) => {
                                                    const meta = controllerStatusMeta[controller.status];
                                                    return (
                                                        <List.Item style={{ paddingInline: 0 }}>
                                                            <div
                                                                style={{
                                                                    width: "100%",
                                                                    border: `1px solid ${colorBorderSecondary}`,
                                                                    borderRadius: 18,
                                                                    padding: 16,
                                                                    background:
                                                                        "linear-gradient(180deg, rgba(255,255,255,0.96) 0%, rgba(248,250,252,0.92) 100%)",
                                                                }}
                                                            >
                                                                <div
                                                                    style={{
                                                                        display: "flex",
                                                                        justifyContent: "space-between",
                                                                        gap: 12,
                                                                        marginBottom: 12,
                                                                    }}
                                                                >
                                                                    <div>
                                                                        <Text strong>{controller.name}</Text>
                                                                        <div>
                                                                            <Text type="secondary">{controller.ip}</Text>
                                                                        </div>
                                                                    </div>
                                                                    <Tag color={meta.color}>{meta.label}</Tag>
                                                                </div>

                                                                <Descriptions
                                                                    column={1}
                                                                    size="small"
                                                                    items={[
                                                                        {
                                                                            key: "fw",
                                                                            label: "Прошивка",
                                                                            children: controller.firmware,
                                                                        },
                                                                        {
                                                                            key: "signal",
                                                                            label: "Последний сигнал",
                                                                            children: formatDateTime(controller.lastSignalAt),
                                                                        },
                                                                    ]}
                                                                />
                                                            </div>
                                                        </List.Item>
                                                    );
                                                }}
                                            />
                                        )}
                                    </div>
                                </Card>

                                <Card
                                    variant="borderless"
                                    style={{
                                        borderRadius: 24,
                                        boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)",
                                        background: `linear-gradient(135deg, ${colorPrimary}10 0%, ${colorBgContainer} 100%)`,
                                    }}
                                    styles={{ body: { padding: 18 } }}
                                >
                                    <Title level={4} style={{ marginTop: 0, marginBottom: 8 }}>
                                        Контур подключения
                                    </Title>
                                    <Text style={{ color: colorTextSecondary }}>
                                        Сначала регистрируете оборудование и контроллеры, затем делаете привязку. Непривязанные
                                        контроллеры автоматически остаются в очереди ожидания.
                                    </Text>

                                    <Alert
                                        style={{ marginTop: 18, borderRadius: 18, background: "#ffffffb8" }}
                                        type="info"
                                        showIcon
                                        icon={<CheckCircleOutlined />}
                                        title={`Без контроллера сейчас ${equipmentWithoutController.length} ед.`}
                                        description='Используйте действие «Прикрепить» в таблице или кнопку привязки справа.'
                                    />
                                </Card>
                            </div>
                        </motion.div>
                    </Col>
                </Row>
            </motion.div>

            <EquipmentModal
                open={equipmentModalOpen}
                form={equipmentForm}
                mode={editingEquipment ? "edit" : "create"}
                machineTypeOptions={machineTypeOptions}
                workshopTreeOptions={workshopTreeOptions}
                workshopLoading={workshopLoading}
                onSubmit={handleSubmitEquipment}
                onCancel={closeEquipmentModal}
                onCreateMachineType={handleCreateMachineType}
                createMachineTypeLoading={createMachineTypeMutation.isPending}
                createEquipmentLoading={addMachineMutation.isPending || updateMachineMutation.isPending}
            />

            <ControllerModal
                open={controllerModalOpen}
                form={controllerForm}
                onSubmit={handleAddController}
                onCancel={() => {
                    controllerForm.resetFields();
                    setControllerModalOpen(false);
                }}
            />

            <BindingModal
                open={bindingModalOpen}
                form={bindingForm}
                equipmentOptions={equipmentBindingOptions}
                controllerOptions={controllerBindingOptions}
                showEquipmentSelect={bindingFromWaitingCard}
                onSubmit={handleBindController}
                onCancel={() => {
                    bindingForm.resetFields();
                    setInitialBindingControllerId(null);
                    setInitialBindingId(null);
                    setInitialBindingMachineId(null);
                    setBindingFromWaitingCard(false);
                    setBindingModalOpen(false);
                }}
            />
        </>
    );
}
