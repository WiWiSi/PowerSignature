import { useEffect, useMemo, useState } from "react";
import {
    Alert,
    Button,
    Card,
    Col,
    DatePicker,
    Empty,
    Input,
    Pagination,
    Row,
    Select,
    Space,
    Table,
    Tag,
    Typography,
} from "antd";
import type { ColumnsType } from "antd/es/table";
import { ReloadOutlined, SearchOutlined } from "@ant-design/icons";
import { useQuery } from "@tanstack/react-query";
import { motion } from "framer-motion";
import dayjs, { type Dayjs } from "dayjs";
import { getEquipmentRegister } from "@/features/devices/api";
import { devicesQueryKeys } from "@/features/devices/queryKeys";
import { getMachineType, getWorkshop } from "@/features/analytics/api";
import { analyticsQueryKeys } from "@/features/analytics/queryKeys";
import { type EventLogItem, useEventLog } from "@/features/log/api";
import "./LogForm.css";

const { Title, Text } = Typography;
const { RangePicker } = DatePicker;

const PAGE_SIZE = 5;

type PeriodFilter = "today" | "week" | "month" | "custom";

type FilterState = {
    search: string;
    period: PeriodFilter;
    dateRange: [Dayjs | null, Dayjs | null] | null;
    eventType: string;
    status: string;
    level: string;
    workshopId: string;
    machineTypeId: string;
    machineId: string;
};

const eventTypeLabels: Record<string, string> = {
    status: "Состояние",
    idle: "Простой",
    connection_lost: "Потеря связи",
    need_check: "Нужна проверка",
    cycle: "Производственный цикл",
    unknown_cycle: "Неопознанный цикл",
    binding: "Привязка устройства",
    pattern: "Эталонный паттерн",
};

const eventTypeOptions = [
    { value: "all", label: "Все типы" },
    ...Object.entries(eventTypeLabels).map(([value, label]) => ({ value, label })),
];

const statusOptions = [
    { value: "all", label: "Все статусы" },
    { value: "Активен", label: "Активен" },
    { value: "Закрыт", label: "Закрыт" },
    { value: "Неактивен", label: "Неактивен" },
];

const levelOptions = [
    { value: "all", label: "Все уровни" },
    { value: "Инфо", label: "Инфо" },
    { value: "Предупреждение", label: "Предупреждение" },
    { value: "Критично", label: "Критично" },
];

const periodOptions: { value: PeriodFilter; label: string }[] = [
    { value: "today", label: "Сегодня" },
    { value: "week", label: "Неделя" },
    { value: "month", label: "Месяц" },
    { value: "custom", label: "Период" },
];

const statusColorMap: Record<string, string> = {
    Активен: "processing",
    Закрыт: "success",
    Неактивен: "default",
};

const levelColorMap: Record<string, string> = {
    Инфо: "blue",
    Предупреждение: "orange",
    Критично: "red",
};

const pageTransition = {
    duration: 0.55,
    ease: [0.22, 1, 0.36, 1] as const,
};

const formatQueryDate = (value: Dayjs) => value.format("YYYY-MM-DDTHH:mm:ssZ");

const resolveDateRange = (period: PeriodFilter, customRange: FilterState["dateRange"]) => {
    const now = dayjs();

    if (period === "custom" && customRange?.[0] && customRange?.[1]) {
        return {
            dateFrom: formatQueryDate(customRange[0].startOf("day")),
            dateTo: formatQueryDate(customRange[1].endOf("day")),
        };
    }

    if (period === "today") {
        return {
            dateFrom: formatQueryDate(now.startOf("day")),
            dateTo: formatQueryDate(now.endOf("day")),
        };
    }

    if (period === "month") {
        return {
            dateFrom: formatQueryDate(now.subtract(1, "month").startOf("day")),
            dateTo: formatQueryDate(now.endOf("day")),
        };
    }

    return {
        dateFrom: formatQueryDate(now.subtract(7, "day").startOf("day")),
        dateTo: formatQueryDate(now.endOf("day")),
    };
};

const formatEventTime = (record: EventLogItem) => {
    if (record.timeText) return record.timeText;

    const parsed = dayjs(record.eventTime);
    return parsed.isValid() ? parsed.format("DD.MM HH:mm") : "—";
};

const shortenId = (value?: string | null) => {
    if (!value) return "вЂ”";
    return value.length > 12 ? `${value.slice(0, 12)}...` : value;
};

export function LogForm() {
    const [filters, setFilters] = useState<FilterState>({
        search: "",
        period: "week",
        dateRange: null,
        eventType: "all",
        status: "all",
        level: "all",
        workshopId: "all",
        machineTypeId: "all",
        machineId: "all",
    });
    const [debouncedSearch, setDebouncedSearch] = useState("");
    const [page, setPage] = useState(1);

    useEffect(() => {
        const timeoutId = window.setTimeout(() => {
            setDebouncedSearch(filters.search.trim());
            setPage(1);
        }, 400);

        return () => window.clearTimeout(timeoutId);
    }, [filters.search]);

    const { data: workshops = [], isLoading: workshopsLoading } = useQuery({
        queryKey: analyticsQueryKeys.workshops(),
        queryFn: getWorkshop,
    });

    const { data: machineTypes = [], isLoading: machineTypesLoading } = useQuery({
        queryKey: analyticsQueryKeys.machineTypes(),
        queryFn: getMachineType,
    });

    const { data: equipmentRegister = [], isLoading: equipmentLoading } = useQuery({
        queryKey: devicesQueryKeys.register(),
        queryFn: getEquipmentRegister,
    });

    const workshopOptions = useMemo(
        () => [
            { value: "all", label: "Все цеха" },
            ...workshops.map((workshop) => ({ value: workshop.id, label: workshop.name })),
        ],
        [workshops]
    );

    const machineTypeOptions = useMemo(
        () => [
            { value: "all", label: "Все типы оборудования" },
            ...machineTypes.map((machineType) => ({
                value: String(machineType.id),
                label: machineType.typeName ?? machineType.type_name ?? String(machineType.id),
            })),
        ],
        [machineTypes]
    );

    const equipmentOptions = useMemo(() => {
        const options = Array.from(
            new Map(
                equipmentRegister
                    .filter((item) => item.machineId && item.machineName)
                    .map((item) => [item.machineId, item.machineName])
            ).entries()
        )
            .map(([value, label]) => ({ value, label }))
            .sort((a, b) => a.label.localeCompare(b.label, "ru"));

        return [{ value: "all", label: "Все оборудование" }, ...options];
    }, [equipmentRegister]);

    const { dateFrom, dateTo } = useMemo(
        () => resolveDateRange(filters.period, filters.dateRange),
        [filters.dateRange, filters.period]
    );

    const queryParams = useMemo(
        () => ({
            dateFrom,
            dateTo,
            eventType: filters.eventType === "all" ? null : filters.eventType,
            status: filters.status === "all" ? null : filters.status,
            level: filters.level === "all" ? null : filters.level,
            workshopId: filters.workshopId === "all" ? null : filters.workshopId,
            machineTypeId: filters.machineTypeId === "all" ? null : Number(filters.machineTypeId),
            machineId: filters.machineId === "all" ? null : filters.machineId,
            search: debouncedSearch || null,
            limit: 1000,
            offset: 0,
        }),
        [dateFrom, dateTo, debouncedSearch, filters]
    );

    const eventLogQuery = useEventLog(queryParams);
    const eventRows = useMemo(() => eventLogQuery.data ?? [], [eventLogQuery.data]);
    const pagedEventRows = useMemo(
        () => eventRows.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE),
        [eventRows, page]
    );
    const isInitialLoading = eventLogQuery.isLoading && !eventLogQuery.data;

    const columns: ColumnsType<EventLogItem> = [
        {
            title: "Время",
            key: "time",
            width: 120,
            render: (_, record) => (
                <Text className="log-form__numeric-text">{formatEventTime(record)}</Text>
            ),
        },
        {
            title: "Оборудование",
            key: "equipment",
            width: 240,
            render: (_, record) => (
                <Space direction="vertical" size={0}>
                    <Text strong>{record.machineName || "Не указано"}</Text>
                    <Text type="secondary" style={{ fontSize: 12 }}>
                        {record.nameSection || record.workshopName || "—"}
                    </Text>
                </Space>
            ),
        },
        {
            title: "Событие",
            key: "event",
            width: 280,
            render: (_, record) => (
                <Space direction="vertical" size={0}>
                    <Text>{record.eventName || "вЂ”"}</Text>
                    <Text type="secondary" style={{ fontSize: 12 }}>
                        {record.eventType ? eventTypeLabels[record.eventType] ?? record.eventType : "вЂ”"} • {shortenId(record.sourceId)}
                    </Text>
                </Space>
            ),
        },
        {
            title: "Статус",
            dataIndex: "status",
            key: "status",
            width: 130,
            render: (value: string | null) => (
                <Tag color={value ? statusColorMap[value] ?? "default" : "default"}>
                    {value || "—"}
                </Tag>
            ),
        },
        {
            title: "Длительность",
            dataIndex: "durationText",
            key: "durationText",
            width: 130,
            render: (value: string | null) => value || "—",
        },
        {
            title: "Комментарий",
            dataIndex: "comment",
            key: "comment",
            ellipsis: true,
            render: (value: string | null) => value?.trim() || "—",
        },
        {
            title: "Уровень",
            dataIndex: "level",
            key: "level",
            width: 150,
            render: (value: string | null) => (
                <Tag color={value ? levelColorMap[value] ?? "default" : "default"}>
                    {value || "—"}
                </Tag>
            ),
        },
    ];

    return (
        <motion.div
            className="log-form"
            initial={{ opacity: 0, y: 26 }}
            animate={{ opacity: 1, y: 0 }}
            transition={pageTransition}
        >
            <Card
                className="log-form__card"
                variant="borderless"
                styles={{ body: { padding: 22 } }}
            >
                <div className="log-form__header">
                    <div>
                        <Title level={4} style={{ margin: 0 }}>
                            Журнал событий
                        </Title>
                        <Text type="secondary">
                            Лента событий оборудования с фильтрами по периоду, типам и статусам.
                        </Text>
                    </div>
                    <Button icon={<ReloadOutlined />} onClick={() => eventLogQuery.refetch()}>
                        Обновить
                    </Button>
                </div>

                <Row gutter={[10, 10]} className="log-form__filters">
                    <Col xs={24} xl={8}>
                        <Input
                            value={filters.search}
                            onChange={(event) => {
                                setFilters((current) => ({ ...current, search: event.target.value }));
                            }}
                            placeholder="Поиск по оборудованию, событию, ID"
                            prefix={<SearchOutlined />}
                        />
                    </Col>
                    <Col xs={12} md={6} xl={4}>
                        <Select
                            value={filters.period}
                            options={periodOptions}
                            onChange={(value) => {
                                setPage(1);
                                setFilters((current) => ({ ...current, period: value }));
                            }}
                            style={{ width: "100%" }}
                        />
                    </Col>
                    <Col xs={12} md={6} xl={5}>
                        <Select
                            value={filters.eventType}
                            options={eventTypeOptions}
                            onChange={(value) => {
                                setPage(1);
                                setFilters((current) => ({ ...current, eventType: value }));
                            }}
                            style={{ width: "100%" }}
                        />
                    </Col>
                    <Col xs={12} md={6} xl={3}>
                        <Select
                            value={filters.status}
                            options={statusOptions}
                            onChange={(value) => {
                                setPage(1);
                                setFilters((current) => ({ ...current, status: value }));
                            }}
                            style={{ width: "100%" }}
                        />
                    </Col>
                    <Col xs={12} md={6} xl={4}>
                        <Select
                            value={filters.level}
                            options={levelOptions}
                            onChange={(value) => {
                                setPage(1);
                                setFilters((current) => ({ ...current, level: value }));
                            }}
                            style={{ width: "100%" }}
                        />
                    </Col>
                    <Col xs={24} md={8}>
                        <Select
                            value={filters.workshopId}
                            options={workshopOptions}
                            loading={workshopsLoading}
                            onChange={(value) => {
                                setPage(1);
                                setFilters((current) => ({ ...current, workshopId: value }));
                            }}
                            style={{ width: "100%" }}
                        />
                    </Col>
                    <Col xs={24} md={8}>
                        <Select
                            value={filters.machineTypeId}
                            options={machineTypeOptions}
                            loading={machineTypesLoading}
                            onChange={(value) => {
                                setPage(1);
                                setFilters((current) => ({ ...current, machineTypeId: value }));
                            }}
                            style={{ width: "100%" }}
                        />
                    </Col>
                    <Col xs={24} md={8}>
                        <Select
                            showSearch
                            value={filters.machineId}
                            options={equipmentOptions}
                            loading={equipmentLoading}
                            optionFilterProp="label"
                            onChange={(value) => {
                                setPage(1);
                                setFilters((current) => ({ ...current, machineId: value }));
                            }}
                            style={{ width: "100%" }}
                        />
                    </Col>
                    {filters.period === "custom" && (
                        <Col xs={24} md={10}>
                            <RangePicker
                                style={{ width: "100%" }}
                                value={filters.dateRange}
                                onChange={(value) => {
                                    setPage(1);
                                    setFilters((current) => ({
                                        ...current,
                                        dateRange: value,
                                    }));
                                }}
                            />
                        </Col>
                    )}
                </Row>

                {eventLogQuery.isError && (
                    <Alert
                        type="error"
                        showIcon
                        message="Не удалось загрузить журнал событий"
                        action={
                            <Button size="small" onClick={() => eventLogQuery.refetch()}>
                                Повторить
                            </Button>
                        }
                    />
                )}

                <div className="log-form__table-shell">
                    <Table<EventLogItem>
                        rowKey={(record, index) => record.eventId ?? `${record.sourceType ?? "event"}-${record.sourceId ?? index}`}
                        loading={isInitialLoading}
                        columns={columns}
                        dataSource={pagedEventRows}
                        pagination={false}
                        scroll={{ x: 1200 }}
                        locale={{
                            emptyText: (
                                <Empty
                                    description={
                                        <Space direction="vertical" size={0}>
                                            <Text>События не найдены</Text>
                                            <Text type="secondary">
                                                Измените фильтры или выберите другой период.
                                            </Text>
                                        </Space>
                                    }
                                />
                            ),
                        }}
                    />
                </div>

                <div className="log-form__footer">
                    <Text type="secondary">
                        {pagedEventRows.length
                            ? `Показано ${(page - 1) * PAGE_SIZE + pagedEventRows.length} из ${eventRows.length}`
                            : "Показано 0 записей"}
                    </Text>
                    <Pagination
                        current={page}
                        pageSize={PAGE_SIZE}
                        total={eventRows.length}
                        showSizeChanger={false}
                        onChange={setPage}
                    />
                </div>
            </Card>
        </motion.div>
    );
}
