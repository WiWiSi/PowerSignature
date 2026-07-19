import { type JSX, useCallback, useEffect, useMemo, useRef, useState } from "react";
import {
    Alert,
    Button,
    Card,
    DatePicker,

    Input,
    Modal,
    Pagination,
    Segmented,
    Select,
    Space,
    Spin,
    Table,
    Tag,
    Typography,
    message,
} from "antd";
import type { ColumnsType } from "antd/es/table";
import type { Dayjs } from "dayjs";
import { isAxiosError } from "axios";
import {
    DeleteOutlined,
    LineChartOutlined,

    PauseCircleOutlined,
    PlayCircleOutlined,
    ReloadOutlined,
    SearchOutlined,
} from "@ant-design/icons";
import { Chart } from "@antv/g2";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
    getPatternChart,
    getPatternRegister,
    type PatternChartPointDto,
    type PatternChartResponseDto,
    type PatternRegisterDto,
    setPatternActive,
} from "@/features/pattern/api";
import { patternQueryKeys } from "@/features/pattern/queryKeys";
import PatternVersionsCell from "@/features/pattern/ui/PatternVersionsCell";
import { RowContextMenu } from "@/shared/api/ui/MyDropdown";
import "./PatternForm.css";

const { Text, Title } = Typography;
const DEFAULT_PAGE_SIZE = 6;
const PATTERN_CHART_HEIGHT = 420;
const PATTERN_CHART_MIN_WIDTH = 720;
const PATTERN_CHART_MAX_WIDTH = 24000;
const PATTERN_CHART_X_STEP_WIDTH = 12;

type PatternActionType = "delete";
type PatternChartMode = "peakEnvelope" | "rms" | "envelopeMean" | "current" | "window";
type PatternChartYScaleOption = 0.5 | 1 | 2 | 4;
type PatternChartXScaleOption = 0.25 | 0.5 | 1 | 2 | 4 | 8 | 12 | 16;

type ContinuousChartPoint = {
    x: number;
    y: number;
    envelopePeak?: number | null;
    envelopeP95?: number | null;
    envelopeMax?: number | null;
    envelopeMean?: number | null;
    currentRms?: number | null;
};

function parseBackendTs(value: string): Date | null {
    if (!value) return null;

    const normalized = value
        .replace(/(\.\d{3})\d+/, "$1")
        .replace("+00:00", "Z");

    const parsed = new Date(normalized);
    return Number.isNaN(parsed.getTime()) ? null : parsed;
}

function formatDateTime(value: string): string {
    const date = parseBackendTs(value);
    if (!date) return "n/a";

    return new Intl.DateTimeFormat("ru-RU", {
        day: "2-digit",
        month: "2-digit",
        year: "numeric",
        hour: "2-digit",
        minute: "2-digit",
    }).format(date);
}

function isActiveStatus(status: string): boolean {
    const normalized = status.trim().toLowerCase();
    return normalized === "активен" || normalized === "active";
}

function statusColor(status: string): "success" | "warning" | "error" | "processing" | "default" {
    const normalized = status.trim().toLowerCase();

    if (!normalized) return "default";
    if (isActiveStatus(status)) return "success";
    if (normalized.includes("ошиб") || normalized.includes("error") || normalized.includes("крит")) {
        return "error";
    }
    if (normalized.includes("warn") || normalized.includes("предуп")) {
        return "warning";
    }
    if (normalized.includes("работ") || normalized.includes("success") || normalized.includes("готов")) {
        return "success";
    }

    return "processing";
}

function buildContinuousChartPoints(points: PatternChartPointDto[]): ContinuousChartPoint[] {
    if (!points.length) return [];

    const result: ContinuousChartPoint[] = [];
    let offset = 0;
    let prevRawX = points[0].x;
    let prevSegmentMaxX = points[0].x;

    for (let index = 0; index < points.length; index += 1) {
        const point = points[index];

        if (index > 0 && point.x < prevRawX) {
            offset += prevSegmentMaxX + 1;
            prevSegmentMaxX = point.x;
        } else {
            prevSegmentMaxX = Math.max(prevSegmentMaxX, point.x);
        }

        result.push({
            x: offset + point.x,
            y: point.y,
            envelopePeak: point.envelopePeak,
            envelopeP95: point.envelopeP95,
            envelopeMax: point.envelopeMax,
            envelopeMean: point.envelopeMean,
            currentRms: point.currentRms,
        });

        prevRawX = point.x;
    }

    return result;
}

function formatAmps(value: number | null | undefined): string {
    if (value === null || value === undefined || !Number.isFinite(value)) return "—";
    return `${new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 2 }).format(value)} A`;
}

function summarizePatternSeries(points: ContinuousChartPoint[]): { mean: number | null; max: number | null } {
    const values = points.map((point) => point.y).filter((value) => Number.isFinite(value));
    if (!values.length) return { mean: null, max: null };

    const sum = values.reduce((acc, value) => acc + value, 0);
    return {
        mean: sum / values.length,
        max: Math.max(...values),
    };
}

function getPatternChartModeLabel(mode: PatternChartMode): string {
    switch (mode) {
        case "peakEnvelope":
            return "Пиковая огибающая";
        case "rms":
            return "RMS тока";
        case "envelopeMean":
            return "Средняя огибающая";
        case "current":
            return "Сырой ток";
        case "window":
            return "Форма окна";
        default:
            return "График";
    }
}

function getPatternChartSeries(chartData: PatternChartResponseDto | null, mode: PatternChartMode): {
    points: ContinuousChartPoint[];
    clampPositive: boolean;
} {
    if (!chartData) {
        return { points: [], clampPositive: true };
    }

    switch (mode) {
        case "current":
            return {
                points: buildContinuousChartPoints(chartData.rawCurrentPoints ?? []),
                clampPositive: false,
            };
        case "window":
            return {
                points: buildContinuousChartPoints(chartData.envelopePoints ?? chartData.points ?? []),
                clampPositive: true,
            };
        case "rms":
            return {
                points: buildContinuousChartPoints(chartData.rmsTrendPoints ?? []),
                clampPositive: true,
            };
        case "envelopeMean":
            return {
                points: buildContinuousChartPoints(chartData.envelopeMeanTrendPoints ?? []),
                clampPositive: true,
            };
        case "peakEnvelope":
        default:
            return {
                points: buildContinuousChartPoints(chartData.peakEnvelopeTrendPoints ?? []),
                clampPositive: true,
            };
    }
}

function PatternChart({
    data,
    xScale,
    yScale,
    clampPositive,
}: {
    data: ContinuousChartPoint[];
    xScale: PatternChartXScaleOption;
    yScale: PatternChartYScaleOption;
    clampPositive: boolean;
}) {
    const containerRef = useRef<HTMLDivElement | null>(null);
    const chartWidth = useMemo(() => {
        if (!data.length) return PATTERN_CHART_MIN_WIDTH;

        const minX = Math.min(...data.map((point) => point.x));
        const maxX = Math.max(...data.map((point) => point.x));
        const xRange = Math.max(1, maxX - minX);

        return Math.min(
            PATTERN_CHART_MAX_WIDTH,
            Math.max(PATTERN_CHART_MIN_WIDTH, xRange * PATTERN_CHART_X_STEP_WIDTH * xScale)
        );
    }, [data, xScale]);

    useEffect(() => {
        if (!containerRef.current) return;

        const yValues = data.map((point) => point.y).filter((value) => Number.isFinite(value));
        const minY = yValues.length ? Math.min(...yValues) : 0;
        const maxY = yValues.length ? Math.max(...yValues) : 1;
        const spread = maxY - minY;
        const padding = spread > 0 ? spread * 0.08 : Math.max(Math.abs(maxY) * 0.08, 0.5);
        const paddedMin = clampPositive ? Math.max(0, minY - padding) : minY - padding;
        const paddedMax = maxY + padding;
        const range = Math.max(paddedMax - paddedMin, 1e-6);
        const scaledRange = range / yScale;
        const yDomain = clampPositive
            ? ([Math.max(0, paddedMax - scaledRange), paddedMax] as const)
            : ([((paddedMin + paddedMax) / 2) - scaledRange / 2, ((paddedMin + paddedMax) / 2) + scaledRange / 2] as const);

        const chart = new Chart({
            container: containerRef.current,
            autoFit: true,
            height: PATTERN_CHART_HEIGHT,
            paddingTop: 20,
            paddingRight: 24,
            paddingBottom: 36,
            paddingLeft: 32,
        });

        chart.scale("y", {
            domain: yDomain,
        });

        chart
            .line()
            .data(data)
            .encode("x", "x")
            .encode("y", "y")
            .style("stroke", "#2563eb")
            .style("lineWidth", 2.2);

        chart.render();

        return () => {
            chart.destroy();
        };
    }, [clampPositive, data, yScale, chartWidth]);

    return (
        <div className="pattern-form__chart-scroll">
            <div
                ref={containerRef}
                className="pattern-form__chart-canvas"
                style={{ width: chartWidth, height: PATTERN_CHART_HEIGHT }}
            />
        </div>
    );
}

type PatternTableRow = PatternRegisterDto & {
    key: string;
    createdAt: Date | null;
};

type PatternGroupedRow = {
    key: string;
    patternId: string;
    detailName: string;
    code: string;
    machineName: string;
    workshopName: string;
    createUser: string;
    data: string;
    status: string;
    versions: PatternTableRow[];
};

type BackendErrorResponse = {
    message?: string;
};

function getErrorMessage(error: unknown, fallbackMessage: string): string {
    if (!isAxiosError(error)) return fallbackMessage;

    return (error.response?.data as BackendErrorResponse | undefined)?.message ?? fallbackMessage;
}

function getNextStatusLabel(previousStatus: string, isActive: boolean): string {
    const normalized = previousStatus.trim().toLowerCase();

    if (normalized.includes("inactive") || normalized.includes("active")) {
        return isActive ? "Active" : "Inactive";
    }

    return isActive ? "Активен" : "Неактивен";
}

function getActionMenuItems(record: PatternGroupedRow, isPending: boolean) {
    const isActive = isActiveStatus(record.status);

    return [
        {
            key: "toggle-status",
            icon: isActive ? <PauseCircleOutlined /> : <PlayCircleOutlined />,
            label: isActive ? "Деактивировать" : "Активировать",
            disabled: isPending,
        },
        {
            key: "build-chart",
            icon: <LineChartOutlined />,
            label: "Построить график",
        },
        {
            type: "divider" as const,
        },
        {
            key: "delete",
            icon: <DeleteOutlined />,
            label: "Удалить",
            danger: true,
        },
    ];
}

const PatternForm = () => {
    const queryClient = useQueryClient();
    const [searchDetail, setSearchDetail] = useState("");
    const [statusFilter, setStatusFilter] = useState<string>("all");
    const [dateRange, setDateRange] = useState<[Dayjs | null, Dayjs | null] | null>(null);
    const [page, setPage] = useState(1);

    const [actionModalType, setActionModalType] = useState<PatternActionType | null>(null);
    const [actionRecord, setActionRecord] = useState<PatternGroupedRow | null>(null);
    const [selectedDeleteVersionId, setSelectedDeleteVersionId] = useState<string | undefined>(undefined);

    const [chartModalOpen, setChartModalOpen] = useState(false);
    const [chartRecord, setChartRecord] = useState<PatternGroupedRow | null>(null);
    const [selectedChartVersionId, setSelectedChartVersionId] = useState<string | undefined>(undefined);
    const [chartLoading, setChartLoading] = useState(false);
    const [chartError, setChartError] = useState<string | null>(null);
    const [chartData, setChartData] = useState<PatternChartResponseDto | null>(null);
    const [chartTitle, setChartTitle] = useState("");
    const [chartMode, setChartMode] = useState<PatternChartMode>("peakEnvelope");
    const [chartXScale, setChartXScale] = useState<PatternChartXScaleOption>(1);
    const [chartYScale, setChartYScale] = useState<PatternChartYScaleOption>(1);

    const {
        data: rawRows = [],
        isLoading,
        isError,
        error,
    } = useQuery({
        queryKey: patternQueryKeys.register(),
        queryFn: getPatternRegister,
        staleTime: 1000 * 60 * 5,
        gcTime: 1000 * 60 * 30,
    });

    const rows = useMemo<PatternTableRow[]>(
        () =>
            rawRows.map((item) => ({
                ...item,
                key: item.id,
                createdAt: parseBackendTs(item.data),
            })),
        [rawRows]
    );

    const statusOptions = useMemo(
        () =>
            [
                { value: "all", label: "Все статусы" },
                ...Array.from(new Set(rows.map((item) => item.status).filter(Boolean))).map((status) => ({
                    value: status,
                    label: status,
                })),
            ] as { value: string; label: string }[],
        [rows]
    );

    const filteredRows = useMemo(() => {
        const normalizedSearch = searchDetail.trim().toLowerCase();
        const from = dateRange?.[0] ? dateRange[0].startOf("day").toDate() : null;
        const to = dateRange?.[1] ? dateRange[1].endOf("day").toDate() : null;

        return rows.filter((item) => {
            const detailMatched =
                normalizedSearch.length === 0 ||
                item.detailName.toLowerCase().includes(normalizedSearch);

            const statusMatched = statusFilter === "all" || item.status === statusFilter;

            const dateMatched =
                !item.createdAt ||
                ((!from || item.createdAt >= from) && (!to || item.createdAt <= to));

            return detailMatched && statusMatched && dateMatched;
        });
    }, [dateRange, rows, searchDetail, statusFilter]);

    const groupedRows = useMemo<PatternGroupedRow[]>(() => {
        const groups = new Map<string, PatternTableRow[]>();

        for (const row of filteredRows) {
            const groupKey = row.partId || `${row.detailName}::${row.code}`;
            const current = groups.get(groupKey);
            if (current) {
                current.push(row);
            } else {
                groups.set(groupKey, [row]);
            }
        }

        const result: PatternGroupedRow[] = [];

        for (const [groupKey, versions] of groups.entries()) {
            const sortedVersions = [...versions].sort((a, b) => {
                const aTs = a.createdAt?.getTime() ?? 0;
                const bTs = b.createdAt?.getTime() ?? 0;
                return bTs - aTs;
            });

            const latest = sortedVersions[0];
            result.push({
                key: groupKey,
                patternId: latest.id,
                detailName: latest.detailName,
                code: latest.code,
                machineName: latest.machineName,
                workshopName: latest.workshopName,
                createUser: latest.createUser,
                data: latest.data,
                status: latest.status,
                versions: sortedVersions,
            });
        }

        return result.sort((a, b) => a.detailName.localeCompare(b.detailName, "ru"));
    }, [filteredRows]);

    const togglePatternActiveMutation = useMutation({
        mutationFn: setPatternActive,
        onSuccess: ({ patternId, isActive }) => {
            queryClient.setQueryData<PatternRegisterDto[]>(patternQueryKeys.register(), (current = []) =>
                current.map((item) =>
                    item.id === patternId
                        ? {
                              ...item,
                              status: getNextStatusLabel(item.status, isActive),
                          }
                        : item
                )
            );
            void queryClient.invalidateQueries({ queryKey: patternQueryKeys.register() });
        },
        onError: (error) => {
            message.error(getErrorMessage(error, "Не удалось изменить статус паттерна"));
        },
    });

    const maxPage = Math.max(1, Math.ceil(groupedRows.length / DEFAULT_PAGE_SIZE));
    const safePage = Math.min(page, maxPage);

    const pagedRows = useMemo(() => {
        const start = (safePage - 1) * DEFAULT_PAGE_SIZE;
        return groupedRows.slice(start, start + DEFAULT_PAGE_SIZE);
    }, [groupedRows, safePage]);

    const columns: ColumnsType<PatternGroupedRow> = [
        {
            title: "Деталь",
            dataIndex: "detailName",
            key: "detailName",
            width: 220,
            render: (value: string, record) => (
                <Space direction="vertical" size={0}>
                    <Text strong>{value}</Text>
                    <Text type="secondary" style={{ fontSize: 12 }}>
                        {record.code}
                    </Text>
                </Space>
            ),
        },
        {
            title: "Оборудование",
            dataIndex: "machineName",
            key: "machineName",
            width: 240,
            render: (value: string, record) => (
                <Space direction="vertical" size={0}>
                    <Text strong>{value}</Text>
                    <Text className="pattern-form__workshop-subtitle">
                        {record.workshopName || "Цех не указан"}
                    </Text>
                </Space>
            ),
        },
        {
            title: "Файл",
            dataIndex: "versions",
            key: "file",
            width: 250,
            render: (_value, record) => (
                <PatternVersionsCell
                    files={record.versions.map((version) => version.file)}
                    detailName={record.detailName}
                />
            ),
        },
        {
            title: "Создал",
            dataIndex: "createUser",
            key: "createUser",
            width: 180,
            ellipsis: true,
        },
        {
            title: "Дата добавления",
            dataIndex: "data",
            key: "data",
            width: 190,
            render: (value: string) => (
                <Text className="pattern-form__numeric-text">{formatDateTime(value)}</Text>
            ),
        },
        {
            title: "Статус",
            dataIndex: "status",
            key: "status",
            width: 170,
            render: (value: string) => (
                <Tag color={statusColor(value)} style={{ borderRadius: 999, paddingInline: 10 }}>
                    {value || "Не указан"}
                </Tag>
            ),
        },
    ];

    const hasActiveFilters =
        searchDetail.trim().length > 0 ||
        statusFilter !== "all" ||
        Boolean(dateRange?.[0]) ||
        Boolean(dateRange?.[1]);

    const resetFilters = () => {
        setSearchDetail("");
        setStatusFilter("all");
        setDateRange(null);
        setPage(1);
    };

    const handleSearchChange = (value: string) => {
        setSearchDetail(value);
        setPage(1);
    };

    const handleStatusChange = (value: string) => {
        setStatusFilter(value);
        setPage(1);
    };

    const handleDateRangeChange = (value: [Dayjs | null, Dayjs | null] | null) => {
        setDateRange(value);
        setPage(1);
    };

    const closeDeleteModal = () => {
        setActionModalType(null);
        setActionRecord(null);
        setSelectedDeleteVersionId(undefined);
    };

    const openChartModal = (record: PatternGroupedRow) => {
        setChartRecord(record);
        setSelectedChartVersionId(record.versions[0]?.id);
        setChartTitle(`${record.detailName}`);
        setChartData(null);
        setChartError(null);
        setChartMode("peakEnvelope");
        setChartXScale(1);
        setChartYScale(1);
        setChartModalOpen(true);
    };

    const closeChartModal = () => {
        setChartModalOpen(false);
        setChartRecord(null);
        setSelectedChartVersionId(undefined);
        setChartData(null);
        setChartError(null);
        setChartLoading(false);
        setChartTitle("");
        setChartMode("peakEnvelope");
        setChartXScale(1);
        setChartYScale(1);
    };

    const handleActionMenuClick = useCallback((key: string, record: PatternGroupedRow) => {
        if (key === "toggle-status") {
            const isActive = isActiveStatus(record.status);
            if (!record.patternId) {
                message.error("Не удалось определить идентификатор паттерна");
                return;
            }

            void togglePatternActiveMutation.mutateAsync({
                patternId: record.patternId,
                isActive: !isActive,
            });
            return;
        }

        if (key === "build-chart") {
            openChartModal(record);
            return;
        }

        if (key === "delete") {
            setActionModalType("delete");
            setActionRecord(record);
            setSelectedDeleteVersionId(record.versions[0]?.id);
        }
    }, [togglePatternActiveMutation]);

    useEffect(() => {
        if (!chartModalOpen || !chartRecord || !selectedChartVersionId) return;

        const selectedVersion = chartRecord.versions.find((version) => version.id === selectedChartVersionId);
        if (!selectedVersion) return;

        let cancelled = false;

        const load = async () => {
            try {
                setChartLoading(true);
                setChartError(null);

                const response = await getPatternChart(selectedVersion.rawUri);
                if (cancelled) return;

                setChartData(response);
                setChartTitle(`${chartRecord.detailName} • ${selectedVersion.file}`);
            } catch {
                if (!cancelled) {
                    setChartData(null);
                    setChartError("Не удалось построить график паттерна");
                }
            } finally {
                if (!cancelled) {
                    setChartLoading(false);
                }
            }
        };

        void load();

        return () => {
            cancelled = true;
        };
    }, [chartModalOpen, chartRecord, selectedChartVersionId]);

    const rowRecordMap = useMemo(() => new Map(pagedRows.map((item) => [item.key, item])), [pagedRows]);

    const tableComponents = useMemo(
        () => ({
            body: {
                row: (props: JSX.IntrinsicElements["tr"]) => {
                    const key = String((props as { "data-row-key"?: string })["data-row-key"] ?? "");
                    const record = rowRecordMap.get(key);

                    if (!record) return <tr {...props} />;

                    const isTogglePending =
                        togglePatternActiveMutation.isPending &&
                        togglePatternActiveMutation.variables?.patternId === record.patternId;

                    return (
                        <RowContextMenu
                            record={record}
                            items={getActionMenuItems(record, isTogglePending)}
                            onClick={handleActionMenuClick}
                        >
                            <tr {...props} />
                        </RowContextMenu>
                    );
                },
            },
        }),
        [handleActionMenuClick, rowRecordMap, togglePatternActiveMutation.isPending, togglePatternActiveMutation.variables]
    );

    const deleteVersionOptions = useMemo(
        () =>
            (actionRecord?.versions ?? []).map((version) => ({
                value: version.id,
                label: version.file,
            })),
        [actionRecord]
    );

    const chartVersionOptions = useMemo(
        () =>
            (chartRecord?.versions ?? []).map((version) => ({
                value: version.id,
                label: version.file,
            })),
        [chartRecord]
    );

    const chartSeries = useMemo(
        () => getPatternChartSeries(chartData, chartMode),
        [chartData, chartMode]
    );
    const chartSeriesSummary = useMemo(
        () => summarizePatternSeries(chartSeries.points),
        [chartSeries.points]
    );

    const handleDeleteSubmit = () => {
        if (!actionRecord || !selectedDeleteVersionId) return;

        const selectedVersion = actionRecord.versions.find((version) => version.id === selectedDeleteVersionId);
        if (!selectedVersion) {
            message.error("Не удалось определить выбранный файл");
            return;
        }

        console.log("Удалить файл", {
            detail: actionRecord.detailName,
            file: selectedVersion.file,
            rawUri: selectedVersion.rawUri,
            record: actionRecord,
        });
        closeDeleteModal();
    };

    const isDeleteModalOpen = actionModalType === "delete" && Boolean(actionRecord);

    return (
        <div className="pattern-form">
            <Card variant="borderless" className="pattern-form__card" classNames={{ body: "pattern-form__card-body" }}>
                <div className="pattern-form__header">
                    <div className="pattern-form__header-text">
                        <Title level={4} className="pattern-form__title">
                            Реестр паттернов
                        </Title>
                        <Text type="secondary">
                            Поиск по детали, фильтрация по статусу и дате добавления
                        </Text>
                    </div>
                </div>

                <div className="pattern-form__toolbar">
                    <div className="pattern-form__search">
                        <Input
                            allowClear
                            value={searchDetail}
                            onChange={(event) => handleSearchChange(event.target.value)}
                            placeholder="Поиск по детали"
                            className="pattern-form__full-width"
                            prefix={<SearchOutlined />}
                        />
                    </div>

                    <div className="pattern-form__status">
                        <Select
                            value={statusFilter}
                            onChange={handleStatusChange}
                            options={statusOptions}
                            className="pattern-form__full-width"
                        />
                    </div>

                    <div className="pattern-form__date-range">
                        <DatePicker.RangePicker
                            value={dateRange}
                            onChange={handleDateRangeChange}
                            className="pattern-form__full-width"
                            placeholder={["Дата от", "Дата до"]}
                            format="DD.MM.YYYY"
                            allowClear
                        />
                    </div>

                    <Button
                        type="default"
                        icon={<ReloadOutlined />}
                        onClick={resetFilters}
                        disabled={!hasActiveFilters}
                        className={`pattern-form__reset-button ${
                            hasActiveFilters
                                ? "pattern-form__reset-button--active"
                                : "pattern-form__reset-button--inactive"
                        }`}
                    >
                        Сбросить фильтры
                    </Button>
                </div>

                {isError && (
                    <Alert
                        type="error"
                        showIcon
                        message="Не удалось загрузить паттерны"
                        description={error instanceof Error ? error.message : "Повторите попытку позже"}
                    />
                )}

                <div className="pattern-form__table-shell">
                    <Table<PatternGroupedRow>
                        rowKey="key"
                        loading={isLoading}
                        columns={columns}
                        dataSource={pagedRows}
                        components={tableComponents}
                        pagination={false}
                        scroll={{ x: 1160 }}
                        locale={{ emptyText: "Нет паттернов по выбранным фильтрам" }}
                        rowClassName={() => "pattern-form__row"}
                    />
                </div>

                <div className="pattern-form__footer">
                    <Text type="secondary">
                        Показано {pagedRows.length} из {groupedRows.length}
                    </Text>
                    <Pagination
                        current={safePage}
                        pageSize={DEFAULT_PAGE_SIZE}
                        total={groupedRows.length}
                        onChange={(nextPage) => {
                            setPage(nextPage);
                        }}
                    />
                </div>
            </Card>

            <Modal
                title="Удалить файл паттерна"
                open={isDeleteModalOpen}
                onCancel={closeDeleteModal}
                onOk={handleDeleteSubmit}
                okText="Удалить"
                cancelText="Отмена"
                okButtonProps={{
                    danger: true,
                    disabled: !selectedDeleteVersionId,
                }}
                destroyOnHidden
            >
                <Space direction="vertical" size={12} style={{ width: "100%" }}>
                    <Text type="secondary">
                        {actionRecord ? `Деталь: ${actionRecord.detailName}` : ""}
                    </Text>
                    <Select
                        value={selectedDeleteVersionId}
                        onChange={setSelectedDeleteVersionId}
                        options={deleteVersionOptions}
                        placeholder="Выберите файл"
                        style={{ width: "100%" }}
                    />
                </Space>
            </Modal>

            <Modal
                title={chartTitle || "График паттерна"}
                open={chartModalOpen}
                onCancel={closeChartModal}
                footer={null}
                width={1440}
                style={{ maxWidth: "96vw" }}
                destroyOnHidden
            >
                <Space direction="vertical" size={12} style={{ width: "100%" }}>
                    <div className="pattern-form__chart-toolbar">
                        <Select
                            value={selectedChartVersionId}
                            onChange={setSelectedChartVersionId}
                            options={chartVersionOptions}
                            placeholder="Выберите файл"
                            style={{ width: "100%", maxWidth: 360 }}
                        />
                        <div className="pattern-form__chart-controls-wrap">
                            <div className="pattern-form__chart-controls">
                                <Text type="secondary" className="pattern-form__chart-scale-label">Режим графика</Text>
                                <Segmented<PatternChartMode>
                                    size="small"
                                    value={chartMode}
                                    onChange={(value) => setChartMode(value)}
                                    options={[
                                        { label: "Пиковая огибающая", value: "peakEnvelope" },
                                        { label: "RMS", value: "rms" },
                                        { label: "Средняя огибающая", value: "envelopeMean" },
                                        { label: "Сырой ток", value: "current" },
                                        { label: "Форма окна", value: "window" },
                                    ]}
                                />
                            </div>
                            <div className="pattern-form__chart-controls">
                                <Text type="secondary" className="pattern-form__chart-scale-label">Масштаб X</Text>
                                <Segmented<PatternChartXScaleOption>
                                    size="small"
                                    value={chartXScale}
                                    onChange={(value) => setChartXScale(value)}
                                    options={[
                                        { label: "0.25x", value: 0.25 },
                                        { label: "0.5x", value: 0.5 },
                                        { label: "1x", value: 1 },
                                        { label: "2x", value: 2 },
                                        { label: "4x", value: 4 },
                                        { label: "8x", value: 8 },
                                        { label: "12x", value: 12 },
                                        { label: "16x", value: 16 },
                                    ]}
                                />
                            </div>
                            <div className="pattern-form__chart-controls">
                                <Text type="secondary" className="pattern-form__chart-scale-label">Масштаб Y</Text>
                                <Segmented<PatternChartYScaleOption>
                                    size="small"
                                    value={chartYScale}
                                    onChange={(value) => setChartYScale(value)}
                                    options={[
                                        { label: "0.5x", value: 0.5 },
                                        { label: "1x", value: 1 },
                                        { label: "2x", value: 2 },
                                        { label: "4x", value: 4 },
                                    ]}
                                />
                            </div>
                        </div>
                    </div>

                    {!chartLoading && !chartError && chartSeries.points.length ? (
                        <Text type="secondary">
                            {getPatternChartModeLabel(chartMode)}: среднее {formatAmps(chartSeriesSummary.mean)}, максимум {formatAmps(chartSeriesSummary.max)}
                        </Text>
                    ) : null}

                    {chartLoading ? (
                        <div style={{ display: "grid", placeItems: "center", minHeight: 240 }}>
                            <Spin size="large" />
                        </div>
                    ) : chartError ? (
                        <Alert type="error" showIcon message={chartError} />
                    ) : chartSeries.points.length ? (
                        <PatternChart
                            data={chartSeries.points}
                            xScale={chartXScale}
                            yScale={chartYScale}
                            clampPositive={chartSeries.clampPositive}
                        />
                    ) : (
                        <Alert type="warning" showIcon message="Нет данных для построения графика" />
                    )}
                </Space>
            </Modal>
        </div>
    );
};

export default PatternForm;
