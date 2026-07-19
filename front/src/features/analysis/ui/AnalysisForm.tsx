import { type ComponentPropsWithoutRef, useCallback, useMemo, useState } from "react";
import {
    Alert,
    Button,
    Card,
    Col,
    Empty,
    Form,
    Pagination,
    Row,
    Segmented,
    Skeleton,
    Space,
    Table,
    Tag,
    Typography,
    message,
    theme,
} from "antd";
import type { ColumnsType } from "antd/es/table";
import { ReloadOutlined, StarOutlined } from "@ant-design/icons";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { motion } from "framer-motion";
import type { PatternAllInfoItem, PatternChartPoint, PatternCompareChartResponse } from "@/features/analysis/api";
import { createPattern, usePatternAllInfo, usePatternCompareChart } from "@/features/analysis/api";
import { formatDate, formatDetailLabel, formatDuration, formatTime, getPatternTitle } from "@/features/analysis/lib/formatters";
import { analysisQueryKeys } from "@/features/analysis/queryKeys";
import CreatePatternModal, { type CreatePatternFormValues } from "@/features/analysis/ui/CreatePatternModal";
import { RowContextMenu } from "@/shared/api/ui/MyDropdown";
import { useAppSelector } from "@/app/store/hooks.ts";
import "./AnalysisForm.css";

const { Title, Text } = Typography;
const DEFAULT_PAGE_SIZE = 6;
const CHART_HEIGHT = 400;
const CHART_MIN_WIDTH = 560;
const CHART_POINT_WIDTH_CONTINUOUS = 0.16;
const CHART_POINT_WIDTH_TREND = 3.2;

type ComparisonChartRow = {
    x: number;
    pattern: number | null;
    cycle: number | null;
    patternPoint: PatternChartPoint | null;
    cyclePoint: PatternChartPoint | null;
};

type LegendSeriesKey = "pattern" | "cycle";
type ChartMode = "rms" | "peakEnvelope" | "envelopeMean" | "current" | "window";
type YScaleOption = 0.5 | 1 | 2 | 4;
type XScaleOption = 0.25 | 0.5 | 1 | 2 | 4 | 8 | 12 | 16;

type ChartSeries = {
    patternPoints: PatternChartPoint[];
    cyclePoints: PatternChartPoint[];
    patternLabel: string;
    cycleLabel: string;
    unitLabel: string;
    lineType: "linear" | "stepAfter";
    continuous: boolean;
    xLabel: string;
    pointWidth: number;
    clampPositive: boolean;
};

function isRecognized(item: PatternAllInfoItem | null | undefined): boolean {
    return Boolean(item?.patternId);
}

function getEquipmentSubtitle(item: PatternAllInfoItem): string {
    const workshop = item.workshopName?.trim();
    const section = item.nameSection?.trim();

    if (workshop && section) return `${workshop} - ${section}`;
    if (workshop) return workshop;
    if (section) return section;
    return "Не указано";
}

function getDetailTitle(item: PatternAllInfoItem): string {
    if (!item.patternId) return "Не распознано";
    return item.partCode?.trim() || item.partName?.trim() || "—";
}

function getProbabilityText(item: PatternAllInfoItem): string {
    if (item.similarity === null || item.similarity === undefined) return "—";
    return `${new Intl.NumberFormat("ru-RU", {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
    }).format(item.similarity)}%`;
}

function getProbabilityDescription(item: PatternAllInfoItem | null): string {
    if (!item) return "Выберите цикл анализа";
    if (item.similarity === null || item.similarity === undefined) return "Вероятность определения недоступна";

    if (!item.patternId) {
        return "Вероятность, что это неизвестный цикл";
    }

    const detailName = formatDetailLabel(item.partCode?.trim() || item.partName?.trim());
    return `Вероятность, что это ${detailName}`;
}

function formatAmps(value: number | null | undefined): string {
    if (value === null || value === undefined || !Number.isFinite(value)) return "—";
    return `${new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 2 }).format(value)} A`;
}

function formatAxisNumber(value: number | null | undefined): string {
    if (value === null || value === undefined || !Number.isFinite(value)) return "—";
    return value.toLocaleString("ru-RU", { maximumFractionDigits: 2 });
}

function summarizeSeries(points: PatternChartPoint[]): { mean: number | null; last: number | null; max: number | null } {
    const values = points
        .map((point) => Number(point.y))
        .filter((value) => Number.isFinite(value));

    if (values.length === 0) {
        return { mean: null, last: null, max: null };
    }

    const sum = values.reduce((acc, value) => acc + value, 0);
    return {
        mean: sum / values.length,
        last: values[values.length - 1] ?? null,
        max: Math.max(...values),
    };
}

function formatTooltipMetric(label: string, value: number | null | undefined, unit = "A"): string {
    if (value === null || value === undefined || !Number.isFinite(value)) return `${label}: —`;
    return `${label}: ${new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 3 }).format(value)} ${unit}`;
}

function getStatusTag(recognized: boolean) {
    return (
        <Tag color={recognized ? "success" : "warning"} style={{ borderRadius: 999, paddingInline: 10, fontWeight: 500 }}>
            {recognized ? "Распознано" : "Не распознано"}
        </Tag>
    );
}

function getChartSubtitle(
    item: PatternAllInfoItem | null,
    recognized: boolean,
    chartData: PatternCompareChartResponse | undefined,
    chartMode: ChartMode,
    chartSeries: ChartSeries
): string {
    if (!item) return "Выберите цикл для просмотра графика";

    const machineName = item.machineName?.trim() || "Оборудование не указано";
    const cycleSummary = summarizeSeries(chartSeries.cyclePoints);
    const metricText = chartData
        ? chartMode === "rms"
            ? `Средний RMS: ${formatAmps(cycleSummary.mean)}`
            : chartMode === "peakEnvelope"
                ? `Пиковая огибающая: среднее ${formatAmps(cycleSummary.mean)}, максимум ${formatAmps(cycleSummary.max)}`
                : chartMode === "envelopeMean"
                    ? `Средняя огибающая: ${formatAmps(cycleSummary.mean)}`
                : chartMode === "window"
                    ? `P95 окна: ${formatAmps(chartData.cycleFeatures?.envelopeP95)}`
                    : `Пик тока: ${formatAmps(cycleSummary.max)}`
        : null;

    if (!recognized) {
        return [machineName, "цикл не распознан", metricText].filter(Boolean).join(" • ");
    }

    const detailName = formatDetailLabel(item.partCode?.trim() || item.partName?.trim());
    return [machineName, detailName, metricText].filter(Boolean).join(" • ");
}

function buildContinuousChartPoints(raw: PatternChartPoint[]): PatternChartPoint[] {
    const points = raw
        .map((point) => ({
            ...point,
            x: Number(point.x),
            y: Number(point.y),
        }))
        .filter((point) => Number.isFinite(point.x) && Number.isFinite(point.y));

    if (!points.length) return [];

    const result: PatternChartPoint[] = [];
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
        });

        prevRawX = point.x;
    }

    return result;
}

function buildComparisonChartData(patternPoints: PatternChartPoint[], cyclePoints: PatternChartPoint[], continuous: boolean): ComparisonChartRow[] {
    const normalizedPattern = continuous ? buildContinuousChartPoints(patternPoints) : patternPoints;
    const normalizedCycle = continuous ? buildContinuousChartPoints(cyclePoints) : cyclePoints;
    const xValues = new Set<number>();

    for (const point of normalizedPattern) xValues.add(point.x);
    for (const point of normalizedCycle) xValues.add(point.x);

    const patternMap = new Map(normalizedPattern.map((point) => [point.x, point]));
    const cycleMap = new Map(normalizedCycle.map((point) => [point.x, point]));

    return Array.from(xValues)
        .sort((a, b) => a - b)
        .map((x) => ({
            x,
            pattern: patternMap.get(x)?.y ?? null,
            cycle: cycleMap.get(x)?.y ?? null,
            patternPoint: patternMap.get(x) ?? null,
            cyclePoint: cycleMap.get(x) ?? null,
        }));
}

function getChartSeries(chartData: PatternCompareChartResponse | undefined, chartMode: ChartMode): ChartSeries {
    if (!chartData) {
        return {
            patternPoints: [],
            cyclePoints: [],
            patternLabel: "",
            cycleLabel: "",
            unitLabel: "A",
            lineType: "linear",
            continuous: false,
            xLabel: "Окно",
            pointWidth: CHART_POINT_WIDTH_TREND,
            clampPositive: true,
        };
    }

    switch (chartMode) {
        case "current":
            return {
                patternPoints: chartData.patternRawCurrentPoints ?? [],
                cyclePoints: chartData.cycleRawCurrentPoints ?? [],
                patternLabel: "Эталонный сырой ток",
                cycleLabel: "Фактический сырой ток",
                unitLabel: "A",
                lineType: "linear",
                continuous: true,
                xLabel: "Отсчёт",
                pointWidth: CHART_POINT_WIDTH_CONTINUOUS,
                clampPositive: false,
            };
        case "window":
            return {
                patternPoints: chartData.patternPoints ?? [],
                cyclePoints: chartData.cyclePoints ?? [],
                patternLabel: "Эталонная форма окна",
                cycleLabel: "Фактическая форма окна",
                unitLabel: "A",
                lineType: "linear",
                continuous: true,
                xLabel: "Отсчёт",
                pointWidth: CHART_POINT_WIDTH_CONTINUOUS,
                clampPositive: true,
            };
        case "peakEnvelope":
            return {
                patternPoints: chartData.patternPeakEnvelopeTrendPoints ?? [],
                cyclePoints: chartData.cyclePeakEnvelopeTrendPoints ?? [],
                patternLabel: "Эталонная пиковая огибающая",
                cycleLabel: "Фактическая пиковая огибающая",
                unitLabel: "A",
                lineType: "stepAfter",
                continuous: false,
                xLabel: "Окно",
                pointWidth: CHART_POINT_WIDTH_TREND,
                clampPositive: true,
            };
        case "envelopeMean":
            return {
                patternPoints: chartData.patternEnvelopeMeanTrendPoints ?? [],
                cyclePoints: chartData.cycleEnvelopeMeanTrendPoints ?? [],
                patternLabel: "Эталонная средняя огибающая",
                cycleLabel: "Фактическая средняя огибающая",
                unitLabel: "A",
                lineType: "stepAfter",
                continuous: false,
                xLabel: "Окно",
                pointWidth: CHART_POINT_WIDTH_TREND,
                clampPositive: true,
            };
        case "rms":
        default:
            return {
                patternPoints: chartData.patternRmsTrendPoints ?? [],
                cyclePoints: chartData.cycleRmsTrendPoints ?? [],
                patternLabel: "Эталонный RMS тока",
                cycleLabel: "Фактический RMS тока",
                unitLabel: "A",
                lineType: "stepAfter",
                continuous: false,
                xLabel: "Окно",
                pointWidth: CHART_POINT_WIDTH_TREND,
                clampPositive: true,
            };
    }
}

function getChartTitle(chartMode: ChartMode, hasPattern: boolean): string {
    if (chartMode === "current") {
        return hasPattern ? "Сравнение сырого тока" : "Фактический сырой ток";
    }

    if (chartMode === "window") {
        return hasPattern ? "Сравнение формы окна" : "Фактическая форма окна";
    }

    if (chartMode === "peakEnvelope") {
        return hasPattern ? "Сравнение пиковой огибающей" : "Пиковая огибающая тока";
    }

    if (chartMode === "envelopeMean") {
        return hasPattern ? "Сравнение средней огибающей" : "Средняя огибающая тока";
    }

    return hasPattern ? "Сравнение RMS тока" : "RMS тока";
}

function renderChartLegend(
    series: Array<{ key: LegendSeriesKey; label: string; color: string; enabled: boolean }>,
    onToggle: (key: LegendSeriesKey) => void
) {
    return (
        <div className="analysis-form__legend">
            {series.map((item) => (
                <button
                    key={item.key}
                    type="button"
                    className={`analysis-form__legend-item${item.enabled ? "" : " analysis-form__legend-item--muted"}`}
                    onClick={() => onToggle(item.key)}
                >
                    <span className="analysis-form__legend-line" style={{ background: item.color }} />
                    <span>{item.label}</span>
                </button>
            ))}
        </div>
    );
}

function ComparisonChart({
    data,
    hasPattern,
    showPattern,
    showCycle,
    yScale,
    xScale,
    patternLabel,
    cycleLabel,
    unitLabel,
    lineType,
    xLabel,
    pointWidth,
    clampPositive,
    chartMode,
}: {
    data: ComparisonChartRow[];
    hasPattern: boolean;
    showPattern: boolean;
    showCycle: boolean;
    yScale: YScaleOption;
    xScale: XScaleOption;
    patternLabel: string;
    cycleLabel: string;
    unitLabel: string;
    lineType: "linear" | "stepAfter";
    xLabel: string;
    pointWidth: number;
    clampPositive: boolean;
    chartMode: ChartMode;
}) {
    const chartWidth = Math.max(CHART_MIN_WIDTH, Math.ceil(data.length * pointWidth * xScale));
    const shouldShowPattern = hasPattern && showPattern;

    const resolveYAxisDomain = ([dataMin, dataMax]: readonly [number, number]): [number, number] => {
        if (!Number.isFinite(dataMin) || !Number.isFinite(dataMax)) return [0, 1];

        const spread = dataMax - dataMin;
        const padding = spread > 0 ? spread * 0.08 : Math.max(Math.abs(dataMax) * 0.08, 0.5);
        const paddedMin = clampPositive ? Math.max(0, dataMin - padding) : dataMin - padding;
        const paddedMax = dataMax + padding;
        const range = Math.max(paddedMax - paddedMin, 1e-6);
        const scaledRange = range / yScale;

        if (clampPositive) {
            return [Math.max(0, paddedMax - scaledRange), paddedMax];
        }

        const center = (paddedMin + paddedMax) / 2;
        const halfRange = scaledRange / 2;
        return [center - halfRange, center + halfRange];
    };

    return (
        <div className="analysis-form__chart-scroll">
            <div className="analysis-form__chart-canvas" style={{ width: chartWidth, height: CHART_HEIGHT }}>
                <ResponsiveContainer width="100%" height="100%">
                    <LineChart data={data} margin={{ top: 8, right: 18, bottom: 8, left: 8 }}>
                        <CartesianGrid stroke="#e2e8f0" strokeDasharray="3 3" />
                        <XAxis dataKey="x" type="number" tickLine={false} axisLine={false} minTickGap={48} />
                        <YAxis
                            tickLine={false}
                            axisLine={false}
                            width={64}
                            domain={resolveYAxisDomain}
                            tickFormatter={(value) => formatAxisNumber(Number(value))}
                            allowDataOverflow={false}
                        />
                        <Tooltip
                            content={({ active, payload, label }) => {
                                if (!active || !payload?.length) return null;

                                const row = payload[0]?.payload as ComparisonChartRow | undefined;
                                const patternPoint = row?.patternPoint ?? null;
                                const cyclePoint = row?.cyclePoint ?? null;

                                return (
                                    <div
                                        style={{
                                            background: "rgba(255,255,255,0.96)",
                                            border: "1px solid #dbe4f0",
                                            borderRadius: 12,
                                            boxShadow: "0 12px 28px rgba(15, 23, 42, 0.12)",
                                            padding: 12,
                                            minWidth: 240,
                                        }}
                                    >
                                        <div style={{ fontWeight: 600, marginBottom: 8 }}>
                                            {xLabel}: {formatAxisNumber(Number(label))}
                                        </div>
                                        {shouldShowPattern ? (
                                            <div style={{ color: "#2563eb", marginBottom: 6 }}>
                                                {formatTooltipMetric(patternLabel, row?.pattern, unitLabel)}
                                            </div>
                                        ) : null}
                                        {showCycle ? (
                                            <div style={{ color: "#f97316", marginBottom: chartMode === "peakEnvelope" ? 8 : 0 }}>
                                                {formatTooltipMetric(cycleLabel, row?.cycle, unitLabel)}
                                            </div>
                                        ) : null}
                                        {chartMode === "peakEnvelope" ? (
                                            <div style={{ color: "#475569", fontSize: 12, display: "grid", gap: 4 }}>
                                                <div>{formatTooltipMetric("Фактическая пиковая огибающая", cyclePoint?.envelopePeak ?? row?.cycle, unitLabel)}</div>
                                                {shouldShowPattern ? (
                                                    <div>{formatTooltipMetric("Эталонная пиковая огибающая", patternPoint?.envelopePeak ?? row?.pattern, unitLabel)}</div>
                                                ) : null}
                                                <div>{formatTooltipMetric("Сырой максимум", cyclePoint?.envelopeMax, unitLabel)}</div>
                                                <div>Метод: фильтрованный пик P95</div>
                                            </div>
                                        ) : null}
                                    </div>
                                );
                            }}
                        />
                        {shouldShowPattern ? (
                            <Line
                                type={lineType}
                                dataKey="pattern"
                                name="pattern"
                                stroke="#2563eb"
                                strokeWidth={1.6}
                                dot={false}
                                isAnimationActive={false}
                                connectNulls
                            />
                        ) : null}
                        {showCycle ? (
                            <Line
                                type={lineType}
                                dataKey="cycle"
                                name="cycle"
                                stroke="#f97316"
                                strokeWidth={1.6}
                                dot={false}
                                isAnimationActive={false}
                                connectNulls
                            />
                        ) : null}
                    </LineChart>
                </ResponsiveContainer>
            </div>
        </div>
    );
}

const pageTransition = {
    duration: 0.55,
    ease: [0.22, 1, 0.36, 1] as const,
};

const AnalysisForm = () => {
    const {
        token: { colorTextSecondary },
    } = theme.useToken();
    const queryClient = useQueryClient();

    const [selectedProductionCycleId, setSelectedProductionCycleId] = useState<string | null>(null);
    const [page, setPage] = useState(1);
    const [showPattern, setShowPattern] = useState(true);
    const [showCycle, setShowCycle] = useState(true);
    const [chartMode, setChartMode] = useState<ChartMode>("peakEnvelope");
    const [yScale, setYScale] = useState<YScaleOption>(1);
    const [xScale, setXScale] = useState<XScaleOption>(1);
    const [createPatternModalOpen, setCreatePatternModalOpen] = useState(false);
    const [createPatternRecord, setCreatePatternRecord] = useState<PatternAllInfoItem | null>(null);
    const [createPatternForm] = Form.useForm<CreatePatternFormValues>();

    const patternAllInfoQuery = usePatternAllInfo();
    const items = useMemo(() => patternAllInfoQuery.data ?? [], [patternAllInfoQuery.data]);
    const resolvedSelectedProductionCycleId = useMemo(() => {
        if (items.length === 0) return null;
        if (selectedProductionCycleId && items.some((item) => item.productionCycleId === selectedProductionCycleId)) {
            return selectedProductionCycleId;
        }
        return items[0].productionCycleId;
    }, [items, selectedProductionCycleId]);

    const selectedItem = useMemo(
        () => items.find((item) => item.productionCycleId === resolvedSelectedProductionCycleId) ?? null,
        [items, resolvedSelectedProductionCycleId]
    );

    const safePage = Math.min(page, Math.max(1, Math.ceil(items.length / DEFAULT_PAGE_SIZE)));
    const pagedItems = useMemo(() => {
        const start = (safePage - 1) * DEFAULT_PAGE_SIZE;
        return items.slice(start, start + DEFAULT_PAGE_SIZE);
    }, [items, safePage]);
    const rowRecordMap = useMemo(() => new Map(pagedItems.map((item) => [item.productionCycleId, item])), [pagedItems]);

    const createPatternMutation = useMutation({
        mutationFn: createPattern,
        onSuccess: async () => {
            message.success("Эталон создан");
            setCreatePatternModalOpen(false);
            setCreatePatternRecord(null);
            createPatternForm.resetFields();

            await Promise.all([
                queryClient.invalidateQueries({ queryKey: analysisQueryKeys.allInfo() }),
                queryClient.invalidateQueries({ queryKey: analysisQueryKeys.compareChart(resolvedSelectedProductionCycleId) }),
            ]);
        },
        onError: () => {
            message.error("Не удалось создать эталон");
        },
    });

    const chartQuery = usePatternCompareChart(resolvedSelectedProductionCycleId);
    const chartData = chartQuery.data;
    const chartSeries = useMemo(() => getChartSeries(chartData, chartMode), [chartData, chartMode]);
    const comparisonData = useMemo(
        () => buildComparisonChartData(chartSeries.patternPoints, chartSeries.cyclePoints, chartSeries.continuous),
        [chartSeries]
    );

    const hasPattern = chartSeries.patternPoints.length > 0;
    const hasCycle = chartSeries.cyclePoints.length > 0;
    const visiblePattern = hasPattern && showPattern;
    const visibleCycle = hasCycle && showCycle;
    const legendSeries = [
        ...(hasPattern ? [{ key: "pattern" as const, label: chartSeries.patternLabel, color: "#2563eb", enabled: showPattern }] : []),
        ...(hasCycle ? [{ key: "cycle" as const, label: chartSeries.cycleLabel, color: "#f97316", enabled: showCycle }] : []),
    ];

    const handleToggleSeries = (key: LegendSeriesKey) => {
        if (key === "pattern") {
            setShowPattern((current) => !current);
            return;
        }

        setShowCycle((current) => !current);
    };

    const handleSelectedCycleChange = (productionCycleId: string) => {
        setSelectedProductionCycleId(productionCycleId);
        setShowPattern(true);
        setShowCycle(true);
        setChartMode("peakEnvelope");
        setYScale(1);
        setXScale(1);
    };

    const openCreatePatternModal = useCallback((record: PatternAllInfoItem) => {
        setCreatePatternRecord(record);
        createPatternForm.setFieldsValue({
            partName: record.partName?.trim() || "",
            partCode: record.partCode?.trim() || "",
            partDescription: "",
        });
        setCreatePatternModalOpen(true);
    }, [createPatternForm]);

    const closeCreatePatternModal = useCallback(() => {
        setCreatePatternModalOpen(false);
        setCreatePatternRecord(null);
        createPatternForm.resetFields();
    }, [createPatternForm]);

    const handleCreatePatternSubmit = useCallback(async () => {
        if (!createPatternRecord) return;

        const values = await createPatternForm.validateFields();
        await createPatternMutation.mutateAsync({
            partName: values.partName.trim(),
            partCode: values.partCode.trim(),
            partDescription: values.partDescription?.trim() || undefined,
            machineId: createPatternRecord.machineId,
            productionCycleId: createPatternRecord.productionCycleId,
            deactivatePrevious: true,
        });
    }, [createPatternForm, createPatternMutation, createPatternRecord]);

    const handleRowMenuClick = useCallback((key: string, record: PatternAllInfoItem) => {
        if (key === "create-pattern") {
            openCreatePatternModal(record);
        }
    }, [openCreatePatternModal]);

    const roleCode = useAppSelector((s) => s.auth.roleCode);
    const isAdminOperator = roleCode === "admin" || roleCode === "operator";
    const tableComponents = useMemo(
        () => ({
            body: {
                row: (props: ComponentPropsWithoutRef<"tr">) => {
                    const key = String((props as { "data-row-key"?: string })["data-row-key"] ?? "");
                    const record = rowRecordMap.get(key);

                    if (!record || record.patternId || !isAdminOperator) {
                        return <tr {...props} />;
                    }

                    return (
                        <RowContextMenu
                            record={record}
                            items={[
                                {
                                    key: "create-pattern",
                                    icon: <StarOutlined />,
                                    label: "Использовать как эталон",
                                },
                            ]}
                            onClick={handleRowMenuClick}
                        >
                            <tr {...props} />
                        </RowContextMenu>
                    );
                },
            },
        }),
        [handleRowMenuClick, rowRecordMap, isAdminOperator]
    );

    const columns = useMemo<ColumnsType<PatternAllInfoItem>>(
        () => [
            {
                title: "Оборудование",
                dataIndex: "machineName",
                key: "machineName",
                width: 280,
                ellipsis: true,
                render: (_value, record) => (
                    <Space direction="vertical" size={0}>
                        <Text strong>{record.machineName?.trim() || "Не указано"}</Text>
                        <Text type="secondary" style={{ fontSize: 12 }}>
                            {getEquipmentSubtitle(record)}
                        </Text>
                    </Space>
                ),
            },
            {
                title: "Деталь",
                key: "detail",
                width: 180,
                ellipsis: true,
                render: (_value, record) => <Text>{getDetailTitle(record)}</Text>,
            },
            {
                title: "Дата / время",
                key: "dateTime",
                width: 260,
                ellipsis: true,
                render: (_value, record) => (
                    <Space direction="vertical" size={0}>
                        <Text strong>{formatDate(record.startAt)}</Text>
                        <Text type="secondary" style={{ fontSize: 12 }}>
                            {`${formatTime(record.startAt)} - ${formatTime(record.endAt)}`}
                        </Text>
                    </Space>
                ),
            },
            {
                title: "Эталон",
                key: "pattern",
                width: 180,
                ellipsis: true,
                render: (_value, record) => <Text>{getPatternTitle(record)}</Text>,
            },
            {
                title: "Вероятность",
                key: "probability",
                width: 120,
                render: (_value, record) => <Text>{getProbabilityText(record)}</Text>,
            },
            {
                title: "Статус",
                key: "status",
                width: 160,
                render: (_value, record) => getStatusTag(isRecognized(record)),
            },
        ],
        []
    );

    const chartTitle = getChartTitle(chartMode, hasPattern);
    const chartSubtitle = getChartSubtitle(selectedItem, hasPattern, chartData, chartMode, chartSeries);

    const tableContent = patternAllInfoQuery.isLoading && items.length === 0 ? (
        <Skeleton active paragraph={{ rows: 6 }} title={false} />
    ) : patternAllInfoQuery.isError ? (
        <Alert
            type="error"
            showIcon
            message="Не удалось загрузить данные анализа сигнатур"
            action={
                <Button size="small" icon={<ReloadOutlined />} onClick={() => void patternAllInfoQuery.refetch()}>
                    Повторить
                </Button>
            }
        />
    ) : items.length === 0 ? (
        <Empty description="Циклы анализа не найдены" />
    ) : (
        <>
            <div className="analysis-form__table-shell">
                <Table<PatternAllInfoItem>
                    rowKey="productionCycleId"
                    columns={columns}
                    dataSource={pagedItems}
                    components={tableComponents}
                    pagination={false}
                    scroll={{ x: 1140 }}
                    rowClassName={(record) =>
                        record.productionCycleId === resolvedSelectedProductionCycleId ? "analysis-form__selected-row" : ""
                    }
                    onRow={(record) => ({
                        onClick: () => handleSelectedCycleChange(record.productionCycleId),
                        style: { cursor: "pointer" },
                    })}
                />
            </div>

            <div className="analysis-form__footer">
                <Text type="secondary">Показано {pagedItems.length} из {items.length}</Text>
                <Pagination
                    current={safePage}
                    pageSize={DEFAULT_PAGE_SIZE}
                    total={items.length}
                    onChange={(nextPage) => setPage(nextPage)}
                />
            </div>
        </>
    );

    return (
        <motion.div className="analysis-form" initial={{ opacity: 0, y: 22 }} animate={{ opacity: 1, y: 0 }} transition={pageTransition}>
            <Card variant="borderless" className="analysis-form__card" classNames={{ body: "analysis-form__card-body" }}>
                <div className="analysis-form__header">
                    <div className="analysis-form__header-text">
                        <Title level={4} className="analysis-form__title">Анализ сигнатур</Title>
                        <Text type="secondary">Циклы анализа, данные распознавания и сравнение сигнатур оборудования.</Text>
                    </div>
                </div>

                {tableContent}
            </Card>

            <Row gutter={[20, 20]} className="analysis-form__stats-row">
                <Col xs={24} md={12} xl={8} className="analysis-form__stats-col">
                    <Card variant="borderless" className="analysis-form__metric-card">
                        <div className="analysis-form__metric-content">
                            <Text className="analysis-form__metric-label">Вероятность определения</Text>
                            <div className="analysis-form__metric-main">
                                <div className="analysis-form__metric-value">{selectedItem ? getProbabilityText(selectedItem) : "-"}</div>
                            </div>
                            <Text className="analysis-form__metric-description" style={{ color: colorTextSecondary }}>
                                {getProbabilityDescription(selectedItem)}
                            </Text>
                        </div>
                    </Card>
                </Col>
                <Col xs={24} md={12} xl={8} className="analysis-form__stats-col">
                    <Card variant="borderless" className="analysis-form__metric-card">
                        <div className="analysis-form__metric-content">
                            <Text className="analysis-form__metric-label">Длительность цикла</Text>
                            <div className="analysis-form__metric-main">
                                <div className="analysis-form__metric-value">{formatDuration(selectedItem?.durationSec)}</div>
                            </div>
                            <Text className="analysis-form__metric-description" style={{ color: colorTextSecondary }}>
                                Время выполнения операции
                            </Text>
                        </div>
                    </Card>
                </Col>
                <Col xs={24} md={12} xl={8} className="analysis-form__stats-col">
                    <Card variant="borderless" className="analysis-form__metric-card" classNames={{ body: "analysis-form__status-card-body" }}>
                        <Text className="analysis-form__metric-label">Статус распознавания</Text>
                        <div className="analysis-form__status-tag-wrap">
                            {selectedItem ? getStatusTag(isRecognized(selectedItem)) : <Tag style={{ borderRadius: 999, paddingInline: 10 }}>Не выбрано</Tag>}
                        </div>
                        <Text className="analysis-form__metric-description" style={{ color: colorTextSecondary }}>
                            {selectedItem
                                ? isRecognized(selectedItem)
                                    ? `Деталь: ${selectedItem.partCode?.trim() || selectedItem.partName?.trim() || "не указана"}`
                                    : "Эталонный паттерн не найден"
                                : "Выберите цикл анализа"}
                        </Text>
                    </Card>
                </Col>
            </Row>

            <Card variant="borderless" className="analysis-form__card" classNames={{ body: "analysis-form__chart-card-body" }}>
                <div className="analysis-form__chart-header">
                    <div>
                        <Title level={4} className="analysis-form__title">{chartTitle}</Title>
                        <Text type="secondary">{chartSubtitle}</Text>
                    </div>
                    <div className="analysis-form__chart-controls-wrap">
                        <div className="analysis-form__chart-controls">
                            <Text type="secondary" className="analysis-form__chart-scale-label">Режим графика</Text>
                            <Segmented<ChartMode>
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
                        <div className="analysis-form__chart-controls">
                            <Text type="secondary" className="analysis-form__chart-scale-label">Масштаб X</Text>
                            <Segmented<XScaleOption>
                                size="small"
                                value={xScale}
                                onChange={(value) => setXScale(value)}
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
                        <div className="analysis-form__chart-controls">
                            <Text type="secondary" className="analysis-form__chart-scale-label">Масштаб Y</Text>
                            <Segmented<YScaleOption>
                                size="small"
                                value={yScale}
                                onChange={(value) => setYScale(value)}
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
                {!resolvedSelectedProductionCycleId ? (
                    <div className="analysis-form__chart-state">
                        <Empty description="Выберите цикл для просмотра графика" />
                    </div>
                ) : chartQuery.isLoading && !chartData ? (
                    <div className="analysis-form__chart-state">
                        <Skeleton active paragraph={{ rows: 8 }} title={false} />
                    </div>
                ) : chartQuery.isError ? (
                    <div className="analysis-form__chart-state">
                        <Empty description="Не удалось загрузить график сравнения">
                            <Button icon={<ReloadOutlined />} onClick={() => void chartQuery.refetch()}>
                                Повторить
                            </Button>
                        </Empty>
                    </div>
                ) : !hasPattern && !hasCycle ? (
                    <div className="analysis-form__chart-state">
                        <Empty description="Нет данных для построения графика" />
                    </div>
                ) : !visiblePattern && !visibleCycle ? (
                    <div className="analysis-form__chart-state">
                        <Empty description="Включите хотя бы одну линию для отображения графика" />
                    </div>
                ) : (
                    <ComparisonChart
                        data={comparisonData}
                        hasPattern={hasPattern}
                        showPattern={showPattern}
                        showCycle={showCycle}
                        yScale={yScale}
                        xScale={xScale}
                        patternLabel={chartSeries.patternLabel}
                        cycleLabel={chartSeries.cycleLabel}
                        unitLabel={chartSeries.unitLabel}
                        lineType={chartSeries.lineType}
                        xLabel={chartSeries.xLabel}
                        pointWidth={chartSeries.pointWidth}
                        clampPositive={chartSeries.clampPositive}
                        chartMode={chartMode}
                    />
                )}
                {resolvedSelectedProductionCycleId && legendSeries.length > 0 ? renderChartLegend(legendSeries, handleToggleSeries) : null}
            </Card>

            <CreatePatternModal
                open={createPatternModalOpen}
                form={createPatternForm}
                loading={createPatternMutation.isPending}
                onSubmit={() => void handleCreatePatternSubmit()}
                onCancel={closeCreatePatternModal}
            />
        </motion.div>
    );
};

export default AnalysisForm;
