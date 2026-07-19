import { Alert, Button, Card, Pagination, Space, Table, Tag, Typography } from "antd";
import type { ColumnsType, TableProps } from "antd/es/table";
import { DeleteOutlined, DisconnectOutlined, EditOutlined, LinkOutlined, PlusOutlined } from "@ant-design/icons";
import { type JSX, useCallback, useMemo } from "react";
import type { ControllerItem, DeviceStatus, EquipmentItem } from "@/features/devices/api";
import { equipmentStatusMeta } from "@/features/devices/ui/lib/constants";
import { formatDateTime, hasKnownDateTime, toStringArray } from "@/features/devices/ui/lib/mappers";
import type { EquipmentColumnFilters } from "@/features/devices/ui/types";
import { RowContextMenu } from "@/shared/api/ui/MyDropdown";

const { Text, Title } = Typography;

type EquipmentTableProps = {
    loading: boolean;
    error: string | null;
    equipment: EquipmentItem[];
    pagedEquipment: EquipmentItem[];
    filteredEquipmentTotal: number;
    equipmentPage: number;
    equipmentPageSize: number;
    equipmentColumnFilters: EquipmentColumnFilters;
    controllerMap: Map<string, ControllerItem>;
    hasAvailableControllers: boolean;
    onFiltersChange: (filters: EquipmentColumnFilters) => void;
    onPageChange: (page: number, pageSize: number) => void;
    onOpenEquipmentModal: () => void;
    onOpenControllerModal: () => void;
    onEditEquipment: (record: EquipmentItem) => void;
    onBindControllerFromRow: (record: EquipmentItem) => void;
    onUnbindControllerFromRow: (record: EquipmentItem) => void;
    colorTextSecondary: string;
};

export function EquipmentTable({
    loading,
    error,
    equipment,
    pagedEquipment,
    filteredEquipmentTotal,
    equipmentPage,
    equipmentPageSize,
    equipmentColumnFilters,
    controllerMap,
    hasAvailableControllers,
    onFiltersChange,
    onPageChange,
    onOpenEquipmentModal,
    // onOpenControllerModal,
    onEditEquipment,
    onBindControllerFromRow,
    onUnbindControllerFromRow,
    colorTextSecondary,
}: EquipmentTableProps) {
    const equipmentStatusOptions = useMemo(
        () => Object.entries(equipmentStatusMeta).map(([value, meta]) => ({ value, label: meta.label })),
        []
    );

    const equipmentShopOptions = useMemo(() => {
        const workshopSections = new Map<string, Set<string>>();

        for (const item of equipment) {
            const workshop = (item.workshopName ?? item.shop ?? "").trim();
            if (!workshop) continue;

            if (!workshopSections.has(workshop)) {
                workshopSections.set(workshop, new Set<string>());
            }

            const explicitSection = item.sectionName?.trim();
            if (explicitSection) {
                workshopSections.get(workshop)?.add(explicitSection);
                continue;
            }

            if (!item.workshopName && item.shop.includes(" - ")) {
                const [legacyWorkshop, ...rest] = item.shop.split(" - ").map((part) => part.trim()).filter(Boolean);
                const legacySection = rest.join(" - ");
                if (legacyWorkshop && legacySection) {
                    if (!workshopSections.has(legacyWorkshop)) {
                        workshopSections.set(legacyWorkshop, new Set<string>());
                    }
                    workshopSections.get(legacyWorkshop)?.add(legacySection);
                }
            }
        }

        return Array.from(workshopSections.entries())
            .sort(([a], [b]) => a.localeCompare(b, "ru"))
            .map(([workshop, sections]) => {
                const children = Array.from(sections)
                    .sort((a, b) => a.localeCompare(b, "ru"))
                    .map((section) => ({
                        text: section,
                        value: `section:${workshop}::${section}`,
                    }));

                return {
                    text: workshop,
                    value: `shop:${workshop}`,
                    children: children.length ? children : undefined,
                };
            });
    }, [equipment]);

    const equipmentTypeFilterOptions = useMemo(
        () =>
            Array.from(new Set(equipment.map((item) => item.type)))
                .sort((a, b) => a.localeCompare(b, "ru"))
                .map((type) => ({ value: type, text: type })),
        [equipment]
    );

    const handleEquipmentTableChange: TableProps<EquipmentItem>["onChange"] = (_pagination, filters) => {
        onFiltersChange({
            status: toStringArray(filters.status),
            shop: toStringArray(filters.shop),
            type: toStringArray(filters.type),
            controllerBinding: toStringArray(filters.controllerBinding),
        });
    };

    const getActionMenuItems = useCallback(
        (record: EquipmentItem) => [
            {
                key: "edit",
                icon: <EditOutlined />,
                label: "Редактировать",
            },
            {
                key: "unbind",
                icon: <DisconnectOutlined />,
                label: "Отвязать",
                disabled: !record.bindingId,
            },
            {
                key: "delete",
                icon: <DeleteOutlined />,
                danger: true,
                label: "Удалить",
            },
        ],
        []
    );

    const handleActionMenuClick = useCallback((key: string, record: EquipmentItem) => {
        if (key === "edit") {
            onEditEquipment(record);
        }
        if (key === "unbind") {
            onUnbindControllerFromRow(record);
        }
        if (key === "delete") {
            console.log("Удалить", record);
        }
    }, [onEditEquipment, onUnbindControllerFromRow]);

    const rowRecordMap = useMemo(() => new Map(pagedEquipment.map((item) => [item.id, item])), [pagedEquipment]);

    const tableComponents = useMemo(
        () => ({
            body: {
                row: (props: JSX.IntrinsicElements["tr"]) => {
                    const key = String((props as { "data-row-key"?: string })["data-row-key"] ?? "");
                    const record = rowRecordMap.get(key);

                    if (!record) return <tr {...props} />;

                    return (
                        <RowContextMenu record={record} items={getActionMenuItems(record)} onClick={handleActionMenuClick}>
                            <tr {...props} />
                        </RowContextMenu>
                    );
                },
            },
        }),
        [getActionMenuItems, handleActionMenuClick, rowRecordMap]
    );

    const equipmentColumns: ColumnsType<EquipmentItem> = [
        {
            title: "Статус",
            dataIndex: "status",
            key: "status",
            width: 156,
            filters: equipmentStatusOptions.map((item) => ({ text: item.label, value: item.value })),
            filteredValue: equipmentColumnFilters.status.length ? equipmentColumnFilters.status : null,
            render: (status: DeviceStatus) => {
                const meta = equipmentStatusMeta[status];
                return (
                    <Tag color={meta.color} style={{ borderRadius: 999, paddingInline: 10 }}>
                        {meta.label}
                    </Tag>
                );
            },
        },
        {
            title: "Цех",
            dataIndex: "shop",
            key: "shop",
            width: 180,
            ellipsis: true,
            filters: equipmentShopOptions,
            filterMode: "tree",
            filterDropdownProps: {
                rootClassName: "equipment-shop-filter-dropdown",
            },
            filteredValue: equipmentColumnFilters.shop.length ? equipmentColumnFilters.shop : null,
            render: (value: string, record) => (
                <Space orientation="vertical" size={0}>
                    <Text strong>{value}</Text>
                    {record.sectionName ? (
                        <Text type="secondary" style={{ fontSize: 12 }}>
                            {record.sectionName}
                        </Text>
                    ) : null}
                </Space>
            ),
        },
        {
            title: "Оборудование",
            dataIndex: "name",
            key: "name",
            width: 220,
            ellipsis: true,
        },
        {
            title: "Тип",
            dataIndex: "type",
            key: "type",
            width: 150,
            filters: equipmentTypeFilterOptions,
            filteredValue: equipmentColumnFilters.type.length ? equipmentColumnFilters.type : null,
        },
        {
            title: "Микроконтроллер",
            dataIndex: "controllerId",
            key: "controllerBinding",
            width: 200,
            filters: [
                { text: "Привязан", value: "bound" },
                { text: "Не привязан", value: "unbound" },
            ],
            filteredValue: equipmentColumnFilters.controllerBinding.length
                ? equipmentColumnFilters.controllerBinding
                : null,
            render: (controllerId?: string) => {
                if (!controllerId) return <Tag color="processing">Не прикреплён</Tag>;

                const controller = controllerMap.get(controllerId);
                if (!controller) return <Text type="secondary">Нет данных</Text>;

                return (
                    <Space orientation="vertical" size={0}>
                        <Text strong>{controller.name}</Text>
                        <Text type="secondary" style={{ fontSize: 12 }}>
                            {controller.ip}
                        </Text>
                    </Space>
                );
            },
        },
        {
            title: "Последний сигнал",
            dataIndex: "lastSignalAt",
            key: "lastSignalAt",
            width: 180,
            render: (value: string | null) =>
                hasKnownDateTime(value) ? (
                    <Text style={{ fontVariantNumeric: "tabular-nums" }}>{formatDateTime(value)}</Text>
                ) : (
                    <Tag>Неизвестно</Tag>
                ),
        },
        {
            title: "Действие",
            key: "action",
            fixed: "right",
            width: 170,
            render: (_, record) => (
                <Space size="middle">
                    <Button
                        type="link"
                        icon={<LinkOutlined />}
                        onClick={() => onBindControllerFromRow(record)}
                        style={{ paddingInline: 0 }}
                        disabled={!record.controllerId && !hasAvailableControllers}
                    >
                        {record.controllerId ? "Сменить привязку" : "Прикрепить"}
                    </Button>
                </Space>
            ),
        },
    ];

    return (
        <Card
            variant="borderless"
            style={{
                borderRadius: 24,
                boxShadow: "0 10px 28px rgba(15, 23, 42, 0.08)",
                border: "1px solid rgba(15, 23, 42, 0.06)",
                background: "linear-gradient(180deg, #ffffff 0%, #fbfdff 100%)",
                height: "100%",
            }}
            styles={{
                body: {
                    height: "100%",
                    display: "flex",
                    flexDirection: "column",
                    gap: 14,
                    padding: 20,
                },
            }}
        >
            <div
                style={{
                    display: "flex",
                    justifyContent: "space-between",
                    alignItems: "flex-start",
                    gap: 16,
                    flexWrap: "wrap",
                    marginBottom: 12,
                }}
            >
                <div>
                    <Title level={4} style={{ margin: 0 }}>
                        Реестр оборудования
                    </Title>
                    <Text style={{ color: colorTextSecondary }}>
                        Статус связи, IP контроллера и последняя телеметрия по каждому объекту.
                    </Text>
                </div>

                <Space wrap>
                    <Button type="primary" icon={<PlusOutlined />} onClick={onOpenEquipmentModal}>
                        Добавить оборудование
                    </Button>
                </Space>
            </div>

            {error && <Alert type="error" title={error} showIcon style={{ marginBottom: 16 }} />}

            <div
                style={{
                    flex: 1,
                    minHeight: 0,
                    borderRadius: 16,
                    border: "1px solid rgba(15, 23, 42, 0.08)",
                    background: "#ffffff",
                    boxShadow: "inset 0 1px 0 rgba(255,255,255,0.8), 0 4px 14px rgba(15, 23, 42, 0.04)",
                    padding: 8,
                }}
            >
                <Table<EquipmentItem>
                    loading={loading}
                    rowKey="id"
                    components={tableComponents}
                    onRow={() => ({ style: { cursor: "pointer" } })}
                    columns={equipmentColumns}
                    dataSource={pagedEquipment}
                    onChange={handleEquipmentTableChange}
                    pagination={false}
                    scroll={{ x: 1120 }}
                    locale={{ emptyText: "Нет оборудования по выбранным фильтрам" }}
                />
            </div>

            <div
                style={{
                    borderTop: "1px solid rgba(5, 5, 5, 0.08)",
                    paddingTop: 12,
                    display: "flex",
                    justifyContent: "space-between",
                    alignItems: "center",
                    gap: 8,
                    flexWrap: "wrap",
                }}
            >
                <Text style={{ color: colorTextSecondary }}>
                    Показано {pagedEquipment.length} из {filteredEquipmentTotal}
                </Text>
                <Pagination
                    current={equipmentPage}
                    pageSize={equipmentPageSize}
                    total={filteredEquipmentTotal}
                    onChange={onPageChange}
                />
            </div>
        </Card>
    );
}
