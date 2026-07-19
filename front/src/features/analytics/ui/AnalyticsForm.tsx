import { useEffect, useMemo, useRef, useState } from "react"
import dayjs, { type Dayjs } from "dayjs"
import {
    Alert,
    Button,
    Card,
    Col,
    DatePicker,
    Divider,
    Empty,
    Grid,
    Modal,
    Pagination,
    Progress,
    Radio,
    Row,
    Select,
    Skeleton,
    Space,
    Spin,
    Statistic,
    Table,
    Tag,
    Typography,
    message,
} from "antd"
import type { ColumnsType } from "antd/es/table"
import {
    // ArrowLeftOutlined,
    BarChartOutlined,
    ClockCircleOutlined,
    DownloadOutlined,
    FileSearchOutlined,
    FileTextOutlined,
    RiseOutlined,
} from "@ant-design/icons"
import { Chart } from "@antv/g2"
import { motion } from "framer-motion"
import { useMutation, useQuery } from "@tanstack/react-query"
import {
    exportReport,
    fetchEnterpriseAnalytics,
    getMachineType,
    getWorkshop,
    type EnterpriseAnalyticsResponse,
    type ReportFormat,
    type ReportExportRequest,
    type SummaryTableItem,
} from "@/features/analytics/api"
import { analyticsQueryKeys } from "@/features/analytics/queryKeys"
import "./AnalyticsForm.css"

const { Title, Text } = Typography
const { RangePicker } = DatePicker

const SUMMARY_PAGE_SIZE = 5
const UNKNOWN_PAGE_SIZE = 5
const getDefaultCustomRange = (): [Dayjs, Dayjs] => {
    const today = dayjs()
    return [today.subtract(6, "day").startOf("day"), today.endOf("day")]
}
const REPORT_FORMAT_OPTIONS: Array<{ value: ReportFormat; label: string }> = [
    { value: "pdf", label: "PDF" },
    { value: "docx", label: "Word" },
    { value: "xlsx", label: "Excel" },
    { value: "zip", label: "Все форматы ZIP" },
]

type TrendMetric = "Загрузка" | "Простой" | "Нет связи" | "Нужна проверка"

type TrendPoint = {
    date: string;
    value: number;
    metric: TrendMetric;
}

type BarPoint = {
    id: string;
    name: string;
    utilization: number;
}

type DonutPoint = {
    name: string;
    value: number;
    durationSec: number;
}

type SummaryRow = SummaryTableItem & {
    key: string;
}

type UnknownCycleRow = EnterpriseAnalyticsResponse["unknownCycles"][number] & {
    key: string;
}

const pageTransition = {
    duration: 0.55,
    ease: [0.22, 1, 0.36, 1] as const,
}

const donutLegendColors: Record<string, string> = {
    "В работе": "#22c55e",
    "Простой": "#f59e0b",
    "Нет связи": "#ef4444",
    "Нужна проверка": "#6366f1",
}

const formatPercent = (value?: number | null) => {
    if (value === null || value === undefined || Number.isNaN(value)) return "-"

    return Number.isInteger(value)
        ? `${value}%`
        : `${new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 1 }).format(value)}%`
}

const formatUpdatedAt = (value: number) =>
    new Intl.DateTimeFormat("ru-RU", {
        day: "2-digit",
        month: "2-digit",
        year: "numeric",
        hour: "2-digit",
        minute: "2-digit",
        second: "2-digit",
    }).format(value)

const formatDateForAxis = (value: string) => {
    const parsed = dayjs(value)
    return parsed.isValid() ? parsed.format("DD.MM") : value
}

const formatQueryDate = (value: Dayjs) => value.format("YYYY-MM-DDTHH:mm:ssZ")

const getReportFileDate = (value: string) => {
    const parsed = dayjs(value)
    return parsed.isValid() ? parsed.format("YYYY-MM-DD") : value.slice(0, 10)
}

const getReportFormatExtension = (format: ReportFormat) => {
    switch (format) {
        case "docx":
            return "docx"
        case "xlsx":
            return "xlsx"
        case "zip":
            return "zip"
        case "pdf":
        default:
            return "pdf"
    }
}

const getReportFormatLabel = (format: ReportFormat) =>
    REPORT_FORMAT_OPTIONS.find((option) => option.value === format)?.label ?? format.toUpperCase()

const buildReportFileName = (dateFrom: string, dateTo: string, format: ReportFormat) =>
    `power-signature-report-${getReportFileDate(dateFrom)}-${getReportFileDate(dateTo)}.${getReportFormatExtension(format)}`

const downloadBlob = (blob: Blob, fileName: string) => {
    const url = URL.createObjectURL(blob)
    const link = document.createElement("a")
    link.href = url
    link.download = fileName
    document.body.appendChild(link)
    link.click()
    link.remove()
    URL.revokeObjectURL(url)
}

const getBlobErrorMessage = async (error: unknown) => {
    if (!(error instanceof Error)) return "?? ??????? ???????????? ?????"

    const responseData = (error as Error & { response?: { data?: unknown } }).response?.data
    if (!(responseData instanceof Blob)) return "?? ??????? ???????????? ?????"

    try {
        const text = (await responseData.text()).trim()
        if (!text) return "?? ??????? ???????????? ?????"

        try {
            const parsed = JSON.parse(text) as { message?: string; error?: string }
            return parsed.message?.trim() || parsed.error?.trim() || "?? ??????? ???????????? ?????"
        } catch {
            return text.slice(0, 200)
        }
    } catch {
        return "?? ??????? ???????????? ?????"
    }
}

const resolveQueryRange = (customRange: [Dayjs | null, Dayjs | null] | null) => {
    if (customRange?.[0] && customRange?.[1]) {
        return {
            dateFrom: formatQueryDate(customRange[0].startOf("day")),
            dateTo: formatQueryDate(customRange[1].endOf("day")),
        }
    }

    const [defaultFrom, defaultTo] = getDefaultCustomRange()

    return {
        dateFrom: formatQueryDate(defaultFrom),
        dateTo: formatQueryDate(defaultTo),
    }
}

const shortenLabel = (label: string, max = 22) =>
    label.length <= max ? label : `${label.slice(0, max - 1)}…`

const AnalyticsForm = () => {
    const [selectedWorkshopId, setSelectedWorkshopId] = useState<string>("all")
    const [selectedMachineTypeId, setSelectedMachineTypeId] = useState<string>("all")
    const [customRange, setCustomRange] = useState<[Dayjs | null, Dayjs | null] | null>(() =>
        getDefaultCustomRange()
    )
    const [summaryPage, setSummaryPage] = useState(1)
    const [unknownPage, setUnknownPage] = useState(1)
    const [isExportModalOpen, setIsExportModalOpen] = useState(false)
    const [reportFormat, setReportFormat] = useState<ReportFormat>("pdf")

    const barChartRef = useRef<HTMLDivElement | null>(null)
    const donutChartRef = useRef<HTMLDivElement | null>(null)
    const trendChartRef = useRef<HTMLDivElement | null>(null)
    const { useBreakpoint } = Grid
    const screens = useBreakpoint()

    const { data: workshops = [], isLoading: workshopsLoading } = useQuery({
        queryKey: analyticsQueryKeys.workshops(),
        queryFn: getWorkshop,
    })

    const { data: machineTypes = [], isLoading: machineTypesLoading } = useQuery({
        queryKey: analyticsQueryKeys.machineTypes(),
        queryFn: getMachineType,
    })

    const workshopOptions = useMemo(
        () => [
            { value: "all", label: "Все цеха" },
            ...workshops.map((workshop) => ({
                value: workshop.id,
                label: workshop.name,
            })),
        ],
        [workshops]
    )

    const equipmentTypeOptions = useMemo(
        () => [
            { value: "all", label: "Все типы" },
            ...machineTypes.map((machineType) => ({
                value: String(machineType.id),
                label: machineType.typeName ?? machineType.type_name ?? String(machineType.id),
            })),
        ],
        [machineTypes]
    )

    const workshopOptionsMap = useMemo(
        () => new Map(workshopOptions.map((option) => [option.value, option.label])),
        [workshopOptions]
    )

    const selectedWorkshopName = selectedWorkshopId === "all"
        ? ""
        : workshopOptionsMap.get(selectedWorkshopId) ?? ""

    const { dateFrom, dateTo } = useMemo(() => resolveQueryRange(customRange), [customRange])

    const analyticsFilters = useMemo(
        () => ({
            dateFrom,
            dateTo,
            workshopId: selectedWorkshopId === "all" ? null : selectedWorkshopId,
            machineTypeId: selectedMachineTypeId === "all" ? null : Number(selectedMachineTypeId),
        }),
        [dateFrom, dateTo, selectedMachineTypeId, selectedWorkshopId]
    )

    const analyticsQuery = useQuery({
        queryKey: analyticsQueryKeys.enterprise(analyticsFilters),
        queryFn: () => fetchEnterpriseAnalytics(analyticsFilters),
        placeholderData: (previousData) => previousData,
    })

    const exportReportMutation = useMutation({
        mutationFn: exportReport,
        onSuccess: (_blob, request) => {
            downloadBlob(_blob, buildReportFileName(request.dateFrom, request.dateTo, request.format))
            void message.success(`${getReportFormatLabel(request.format)}-отчёт сформирован`)
        },
        onError: async (error) => {
            const errorMessage = await getBlobErrorMessage(error)
            void message.error(errorMessage || "Не удалось сформировать отчёт")
        },
    })

    const analyticsData = analyticsQuery.data
    const analyticsMode = analyticsData?.mode ?? (selectedWorkshopId === "all" ? "enterprise" : "workshop")
    const groupType = analyticsData?.groupType ?? (analyticsMode === "enterprise" ? "workshop" : "section")
    const isEnterpriseMode = analyticsMode === "enterprise"
    const reportTypeLabel = isEnterpriseMode
        ? "Аналитика предприятия"
        : `Аналитика цеха ${selectedWorkshopName || "без названия"}`
    const isInitialLoading = analyticsQuery.isLoading && !analyticsData
    // const isRefreshing = analyticsQuery.isFetching && Boolean(analyticsData)

    const headerTitle = isEnterpriseMode
        ? "Аналитика предприятия"
        : `Аналитика предприятия / ${selectedWorkshopName}`
    const headerSubtitle = isEnterpriseMode
        ? "Сводные показатели эффективности оборудования по цехам"
        : "Детализация показателей эффективности по участкам выбранного цеха"
    const scopeText = isEnterpriseMode
        ? "Показатели рассчитаны по всему предприятию"
        : "Показатели рассчитаны только по выбранному цеху"
    const barTitle = isEnterpriseMode ? "Загрузка по цехам" : "Загрузка по участкам"
    const summary = analyticsData?.summary

    const barData = useMemo<BarPoint[]>(
        () =>
            (analyticsData?.loadChart ?? []).map((item) => ({
                id: item.id,
                name: item.name,
                utilization: item.utilizationPercent,
            })),
        [analyticsData]
    )

    const timeStructureData = useMemo<DonutPoint[]>(
        () =>
            (analyticsData?.timeStructure ?? []).map((item) => ({
                name: item.name,
                value: item.percent,
                durationSec: item.durationSec,
            })),
        [analyticsData]
    )

    const trendSeries = useMemo<TrendPoint[]>(
        () =>
            (analyticsData?.loadDynamics ?? []).flatMap((item) => [
                {
                    date: formatDateForAxis(item.date),
                    value: item.loadPercent,
                    metric: "Загрузка" as const,
                },
                {
                    date: formatDateForAxis(item.date),
                    value: item.idlePercent,
                    metric: "Простой" as const,
                },
                {
                    date: formatDateForAxis(item.date),
                    value: item.noConnectionPercent,
                    metric: "Нет связи" as const,
                },
                {
                    date: formatDateForAxis(item.date),
                    value: item.needCheckPercent,
                    metric: "Нужна проверка" as const,
                },
            ]),
        [analyticsData]
    )

    const summaryRows = useMemo<SummaryRow[]>(
        () =>
            (analyticsData?.summaryTable ?? []).map((item) => ({
                ...item,
                key: item.id,
            })),
        [analyticsData]
    )

    const unknownRows = useMemo<UnknownCycleRow[]>(
        () =>
            (analyticsData?.unknownCycles ?? []).map((item, index) => ({
                ...item,
                key: `${item.productionCycleId}-${index}`,
            })),
        [analyticsData]
    )

    useEffect(() => {
        setSummaryPage(1)
        setUnknownPage(1)
    }, [selectedWorkshopId, selectedMachineTypeId, customRange, groupType])

    const pagedSummary = useMemo(() => {
        const start = (summaryPage - 1) * SUMMARY_PAGE_SIZE
        return summaryRows.slice(start, start + SUMMARY_PAGE_SIZE)
    }, [summaryRows, summaryPage])

    const pagedUnknown = useMemo(() => {
        const start = (unknownPage - 1) * UNKNOWN_PAGE_SIZE
        return unknownRows.slice(start, start + UNKNOWN_PAGE_SIZE)
    }, [unknownRows, unknownPage])

    const timeStructureTotal = useMemo(
        () => timeStructureData.reduce((sum, item) => sum + item.value, 0),
        [timeStructureData]
    )
    const workShare = useMemo(
        () => timeStructureData.find((item) => item.name === "В работе")?.value ?? 0,
        [timeStructureData]
    )

    useEffect(() => {
        if (!barChartRef.current || !barData.length) return

        const chart = new Chart({
            container: barChartRef.current,
            autoFit: true,
            height: 300,
            paddingTop: 12,
            paddingLeft: 24,
            paddingBottom: 32,
            paddingRight: isEnterpriseMode ? 12 : 18,
        })

        chart.options({
            type: "interval",
            data: barData,
            encode: {
                x: "name",
                y: "utilization",
                color: () => "#2563eb",
            },
            axis: {
                x: {
                    title: false,
                    labelFormatter: (value: string) =>
                        isEnterpriseMode ? value : shortenLabel(value, 24),
                },
                y: { title: false, labelFormatter: (value: string) => `${value}%` },
            },
            style: {
                maxWidth: 48,
                radiusTopLeft: 8,
                radiusTopRight: 8,
            },
            tooltip: {
                items: [
                    { channel: "x", name: groupType === "workshop" ? "Цех" : "Участок" },
                    { channel: "y", name: "Загрузка, %" },
                ],
            },
        })

        chart.render()
        return () => chart.destroy()
    }, [barData, groupType, isEnterpriseMode])

    useEffect(() => {
        if (!donutChartRef.current || !timeStructureData.length) return

        const chart = new Chart({
            container: donutChartRef.current,
            autoFit: true,
            height: 300,
            paddingTop: 10,
            paddingBottom: 20,
            paddingLeft: 20,
            paddingRight: 20,
        })

        chart.options({
            type: "interval",
            coordinate: {
                type: "theta",
                innerRadius: 0.64,
                outerRadius: 0.9,
            },
            data: timeStructureData,
            transform: [{ type: "stackY" }],
            encode: {
                y: "value",
                color: "name",
            },
            scale: {
                color: {
                    domain: timeStructureData.map((item) => item.name),
                    range: timeStructureData.map(
                        (item) => donutLegendColors[item.name] ?? "#94a3b8"
                    ),
                },
            },
            legend: false,
            style: {
                radius: 8,
                stroke: "#ffffff",
                lineWidth: 4,
            },
            tooltip: {
                items: [{ channel: "y", name: "Доля, %" }],
            },
        })

        chart.render()
        return () => chart.destroy()
    }, [timeStructureData])

    useEffect(() => {
        if (!trendChartRef.current || !trendSeries.length) return

        const chart = new Chart({
            container: trendChartRef.current,
            autoFit: true,
            height: 330,
            paddingTop: 34,
            paddingLeft: 24,
            paddingBottom: 30,
            paddingRight: 18,
        })

        const metricDomain: TrendMetric[] = [
            "Загрузка",
            "Простой",
            "Нет связи",
            "Нужна проверка",
        ]

        chart.options({
            type: "view",
            autoFit: true,
            children: [
                {
                    type: "line",
                    data: trendSeries,
                    encode: {
                        x: "date",
                        y: "value",
                        color: "metric",
                    },
                    scale: {
                        color: {
                            domain: metricDomain,
                            range: ["#2563eb", "#f59e0b", "#ef4444", "#6366f1"],
                        },
                    },
                    style: {
                        lineWidth: 3,
                    },
                    tooltip: false,
                },
                {
                    type: "point",
                    data: trendSeries,
                    encode: {
                        x: "date",
                        y: "value",
                        color: "metric",
                    },
                    scale: {
                        color: {
                            domain: metricDomain,
                            range: ["#2563eb", "#f59e0b", "#ef4444", "#6366f1"],
                        },
                    },
                    style: {
                        r: 3.5,
                    },
                    tooltip: false,
                },
            ],
            axis: {
                x: { title: false },
                y: { title: false, labelFormatter: (value: string) => `${value}%` },
            },
            legend: {
                color: {
                    position: "top",
                },
            },
        })

        chart.render()
        return () => chart.destroy()
    }, [trendSeries])

    const commonColumns = [
        {
            title: "Оборудование",
            dataIndex: "machinesCount",
            key: "machinesCount",
            width: 130,
            render: (value: number) => `${value} ед.`,
        },
        {
            title: "Средняя загрузка",
            dataIndex: "utilizationPercent",
            key: "utilizationPercent",
            width: 170,
            render: (value: number) => (
                <Progress
                    percent={value}
                    size={["100%", 8]}
                    showInfo
                    strokeColor="#2563eb"
                />
            ),
        },
        { title: "Время работы", dataIndex: "workTimeText", key: "workTimeText", width: 130 },
        { title: "Время простоя", dataIndex: "idleTimeText", key: "idleTimeText", width: 130 },
        { title: "Нет связи", dataIndex: "offlineTimeText", key: "offlineTimeText", width: 120 },
        { title: "Циклов", dataIndex: "cyclesCount", key: "cyclesCount", width: 90 },
        {
            title: "Неопознанные процессы",
            dataIndex: "unknownPercent",
            key: "unknownPercent",
            width: 110,
            render: (value: number) => (
                <Tag color={value > 10 ? "error" : "warning"}>{formatPercent(value)}</Tag>
            ),
        },
        {
            title: "Средняя достоверность",
            dataIndex: "confidencePercent",
            key: "confidencePercent",
            width: 130,
            render: (value: number) => (
                <Progress
                    percent={value}
                    size={["100%", 8]}
                    showInfo
                    strokeColor={value >= 90 ? "#16a34a" : "#f59e0b"}
                />
            ),
        },
    ] as const

    const summaryColumns: ColumnsType<SummaryRow> = [
        {
            title: groupType === "workshop" ? "Цех" : "Участок",
            dataIndex: "name",
            key: "name",
            width: groupType === "workshop" ? 140 : 230,
            render: (value: string) => <Text strong>{value}</Text>,
        },
        ...commonColumns,
    ]

    const unknownColumns: ColumnsType<UnknownCycleRow> = isEnterpriseMode
        ? [
              { title: "Время", dataIndex: "timeText", key: "timeText", width: 160 },
              { title: "Цех", dataIndex: "workshop", key: "workshop", width: 110 },
              {
                  title: "Оборудование",
                  dataIndex: "machine",
                  key: "machine",
                  width: 220,
                  ellipsis: true,
              },
              {
                  title: "Длительность",
                  dataIndex: "durationText",
                  key: "durationText",
                  width: 120,
              },
              {
                  title: "Вероятность",
                  dataIndex: "confidencePercent",
                  key: "confidencePercent",
                  width: 120,
                  render: (value: number) => (
                      <Progress
                          percent={value}
                          size={["100%", 7]}
                          strokeColor={value < 50 ? "#ef4444" : "#f59e0b"}
                      />
                  ),
              },
              { title: "Файл", dataIndex: "fileName", key: "fileName", width: 220, ellipsis: true },
          ]
        : [
              { title: "Время", dataIndex: "timeText", key: "timeText", width: 160 },
              { title: "Участок", dataIndex: "section", key: "section", width: 220 },
              {
                  title: "Оборудование",
                  dataIndex: "machine",
                  key: "machine",
                  width: 220,
                  ellipsis: true,
              },
              {
                  title: "Длительность",
                  dataIndex: "durationText",
                  key: "durationText",
                  width: 120,
              },
              {
                  title: "Confidence",
                  dataIndex: "confidencePercent",
                  key: "confidencePercent",
                  width: 120,
                  render: (value: number) => (
                      <Progress
                          percent={value}
                          size={["100%", 7]}
                          strokeColor={value < 50 ? "#ef4444" : "#f59e0b"}
                      />
                  ),
              },
              { title: "Файл", dataIndex: "fileName", key: "fileName", width: 220, ellipsis: true },
          ]

    const handleOpenExportModal = () => {
        setReportFormat("pdf")
        setIsExportModalOpen(true)
    }

    const handleCloseExportModal = () => {
        if (exportReportMutation.isPending) return
        setIsExportModalOpen(false)
    }

    const handleExport = (format: ReportFormat) => {
        const fromDate = dayjs(dateFrom)
        const toDate = dayjs(dateTo)

        if (!fromDate.isValid() || !toDate.isValid() || toDate.isBefore(fromDate)) {
            void message.error("Выберите корректный период отчёта")
            return
        }

        const request: ReportExportRequest = {
            reportType: "enterpriseAnalytics",
            format,
            dateFrom,
            dateTo,
            workshopId: analyticsFilters.workshopId,
            machineTypeId: analyticsFilters.machineTypeId,
        }

        exportReportMutation.mutate(request)
        setIsExportModalOpen(false)
    }

    const handleSummaryRowClick = (record: SummaryRow) => {
        if (!isEnterpriseMode) return

        const matchedOption = workshopOptions.find((option) => option.label === record.name)
        if (matchedOption) {
            setSelectedWorkshopId(matchedOption.value)
        }
    }

    return (
        <motion.div
            className="analytics-form"
            initial={{ opacity: 0, y: 22 }}
            animate={{ opacity: 1, y: 0 }}
            transition={pageTransition}
        >
            {analyticsQuery.isError && (
                <Alert
                    type="error"
                    showIcon
                    message="Не удалось загрузить аналитику предприятия"
                    action={
                        <Button size="small" onClick={() => void analyticsQuery.refetch()}>
                            Повторить
                        </Button>
                    }
                    style={{ marginBottom: 20 }}
                />
            )}

            <Card
                variant="borderless"
                style={{
                    borderRadius: 20,
                    boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)",
                    marginBottom: 20,
                }}
                styles={{ body: { padding: 20 } }}
            >
                <Row gutter={[16, 16]} justify="space-between" align="middle">
                    <Col xs={24} lg={16}>
                        {/*{selectedWorkshopId !== "all" && (*/}
                        {/*    <Button*/}
                        {/*        type="link"*/}
                        {/*        size="small"*/}
                        {/*        style={{ paddingInline: 0, marginBottom: 6 }}*/}
                        {/*        icon={<ArrowLeftOutlined />}*/}
                        {/*        onClick={() => setSelectedWorkshopId("all")}*/}
                        {/*    >*/}
                        {/*        ← Ко всем цехам*/}
                        {/*    </Button>*/}
                        {/*)}*/}
                        <Title level={3} style={{ margin: 0 }}>
                            {headerTitle}
                        </Title>
                        <Text type="secondary" style={{ display: "block" }}>
                            {headerSubtitle}
                        </Text>
                        <Text type="secondary" style={{ fontSize: 12 }}>
                            {scopeText}
                        </Text>
                    </Col>

                    <Col xs={24} lg={8}>
                        <Space style={{ width: "100%", justifyContent: screens.lg ? "flex-end" : "flex-start" }}>
                            <Button
                                icon={<FileSearchOutlined />}
                                onClick={handleOpenExportModal}
                                disabled={isInitialLoading || exportReportMutation.isPending}
                            >
                                Экспорт отчета
                            </Button>
                        </Space>
                        <Text
                            type="secondary"
                            style={{ display: "block", marginTop: 6, textAlign: screens.lg ? "right" : "left" }}
                        >
                            Обновлено: {analyticsQuery.dataUpdatedAt ? formatUpdatedAt(analyticsQuery.dataUpdatedAt) : "-"}
                        </Text>
                        {/*{isRefreshing && (*/}
                        {/*    <Text*/}
                        {/*        type="secondary"*/}
                        {/*        style={{ display: "block", marginTop: 4, textAlign: screens.lg ? "right" : "left" }}*/}
                        {/*    >*/}
                        {/*        Обновление...*/}
                        {/*    </Text>*/}
                        {/*)}*/}
                    </Col>
                </Row>
            </Card>

            <Card
                variant="borderless"
                style={{
                    borderRadius: 20,
                    boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)",
                    marginBottom: 20,
                }}
                styles={{ body: { padding: 20 } }}
            >
                <Row gutter={[12, 12]}>
                    <Col xs={24} md={10}>
                        <RangePicker
                            value={customRange}
                            onChange={(value) => setCustomRange(value ?? null)}
                            style={{ width: "100%" }}
                        />
                    </Col>
                    <Col xs={24} md={7}>
                        <Select
                            value={selectedWorkshopId}
                            onChange={setSelectedWorkshopId}
                            options={workshopOptions}
                            loading={workshopsLoading}
                            style={{ width: "100%" }}
                            placeholder="Цех"
                        />
                    </Col>
                    <Col xs={24} md={7}>
                        <Select
                            value={selectedMachineTypeId}
                            onChange={setSelectedMachineTypeId}
                            options={equipmentTypeOptions}
                            loading={machineTypesLoading}
                            style={{ width: "100%" }}
                            placeholder="Тип оборудования"
                        />
                    </Col>
                </Row>
            </Card>

            <Row gutter={[16, 16]} style={{ marginBottom: 20 }}>
                <Col xs={24} md={12} xl={8}>
                    <Card loading={isInitialLoading} variant="borderless" style={{ borderRadius: 16, boxShadow: "0 6px 18px rgba(15, 23, 42, 0.05)" }}>
                        <Statistic title="Средняя загрузка" value={summary ? formatPercent(summary.avgUtilizationPercent) : "-"} prefix={<RiseOutlined />} />
                        <Text type="secondary">За выбранный период</Text>
                    </Card>
                </Col>
                <Col xs={24} md={12} xl={8}>
                    <Card loading={isInitialLoading} variant="borderless" style={{ borderRadius: 16, boxShadow: "0 6px 18px rgba(15, 23, 42, 0.05)" }}>
                        <Statistic title="Суммарный простой" value={summary?.totalIdleText ?? "-"} prefix={<ClockCircleOutlined />} />
                        <Text type="secondary">{isEnterpriseMode ? "По всем выбранным цехам" : "По выбранному цеху"}</Text>
                    </Card>
                </Col>
                <Col xs={24} md={12} xl={8}>
                    <Card loading={isInitialLoading} variant="borderless" style={{ borderRadius: 16, boxShadow: "0 6px 18px rgba(15, 23, 42, 0.05)" }}>
                        <Statistic title="Производственные циклы" value={summary?.productionCyclesCount ?? "-"} prefix={<BarChartOutlined />} />
                        <Text type="secondary">Завершено за период</Text>
                    </Card>
                </Col>
                <Col xs={24} md={12} xl={8}>
                    <Card loading={isInitialLoading} variant="borderless" style={{ borderRadius: 16, boxShadow: "0 6px 18px rgba(15, 23, 42, 0.05)" }}>
                        <Statistic title="Средний цикл" value={summary?.avgCycleText ?? "-"} />
                        <Text type="secondary">Средняя длительность обработки</Text>
                    </Card>
                </Col>
                <Col xs={24} md={12} xl={8}>
                    <Card loading={isInitialLoading} variant="borderless" style={{ borderRadius: 16, boxShadow: "0 6px 18px rgba(15, 23, 42, 0.05)" }}>
                        <Statistic title="Неизвестные циклы" value={summary ? formatPercent(summary.unknownCyclesPercent) : "-"} valueStyle={{ color: "#d97706" }} />
                        <Text type="secondary">Неопознанные процессы</Text>
                    </Card>
                </Col>
                <Col xs={24} md={12} xl={8}>
                    <Card loading={isInitialLoading} variant="borderless" style={{ borderRadius: 16, boxShadow: "0 6px 18px rgba(15, 23, 42, 0.05)" }}>
                        <Statistic title="Вероятность" value={summary ? formatPercent(summary.avgConfidencePercent) : "-"} valueStyle={{ color: "#16a34a" }} />
                        <Text type="secondary">Средняя достоверность</Text>
                    </Card>
                </Col>
            </Row>

            <Row gutter={[20, 20]} style={{ marginBottom: 20 }} align="stretch">
                <Col xs={24} xl={12} style={{ display: "flex" }}>
                    <Card
                        className="analytics-form__chart-card"
                        variant="borderless"
                        styles={{ body: { padding: 20, width: "100%" } }}
                    >
                        <Title level={4} style={{ marginTop: 0 }}>
                            {barTitle}
                        </Title>
                        {isInitialLoading ? (
                            <Skeleton active paragraph={{ rows: 8 }} />
                        ) : barData.length ? (
                            <div ref={barChartRef} className="analytics-form__chart-canvas" />
                        ) : (
                            <div className="analytics-form__empty-wrap">
                                <Empty description="Нет данных за выбранный период" />
                            </div>
                        )}
                    </Card>
                </Col>
                <Col xs={24} xl={12} style={{ display: "flex" }}>
                    <Card
                        className="analytics-form__chart-card"
                        variant="borderless"
                        styles={{ body: { padding: 20, width: "100%" } }}
                    >
                        <Title level={4} style={{ marginTop: 0 }}>
                            Структура времени оборудования
                        </Title>
                        {isInitialLoading ? (
                            <Skeleton active paragraph={{ rows: 8 }} />
                        ) : timeStructureData.length ? (
                            <div className="analytics-form__donut-layout">
                                <div className="analytics-form__donut-visual">
                                    <div ref={donutChartRef} className="analytics-form__chart-canvas" />
                                    <div className="analytics-form__donut-center">
                                        <div className="analytics-form__donut-center-value">{formatPercent(workShare)}</div>
                                        <div className="analytics-form__donut-center-label">В работе</div>
                                        <div className="analytics-form__donut-center-meta">
                                            100% суммарно
                                        </div>
                                    </div>
                                </div>
                                <div className="analytics-form__donut-legend">
                                    {timeStructureData.map((item) => (
                                        <div key={item.name} className="analytics-form__donut-legend-item">
                                            <div className="analytics-form__donut-legend-title">
                                                <span
                                                    className="analytics-form__donut-legend-dot"
                                                    style={{ background: donutLegendColors[item.name] ?? "#94a3b8" }}
                                                />
                                                <Text>{item.name}</Text>
                                            </div>
                                            <Text strong>{formatPercent(item.value)}</Text>
                                        </div>
                                    ))}
                                </div>
                            </div>
                        ) : (
                            <div className="analytics-form__empty-wrap">
                                <Empty description="Нет данных за выбранный период" />
                            </div>
                        )}
                    </Card>
                </Col>
            </Row>

            <Card
                className="analytics-form__chart-card"
                variant="borderless"
                style={{ marginBottom: 20 }}
                styles={{ body: { padding: 20 } }}
            >
                <Title level={4} style={{ marginTop: 0 }}>
                    Динамика загрузки за период
                </Title>
                {isInitialLoading ? (
                    <Skeleton active paragraph={{ rows: 9 }} />
                ) : trendSeries.length ? (
                    <div ref={trendChartRef} style={{ width: "100%", height: 330, marginTop: 6 }} />
                ) : (
                    <div className="analytics-form__empty-wrap">
                        <Empty description="Нет данных за выбранный период" />
                    </div>
                )}
            </Card>

            <Row gutter={[20, 20]} style={{ marginBottom: 20 }} align="stretch">
                <Col span={24} style={{ display: "flex" }}>
                    <Card
                        className="analytics-form__table-card"
                        variant="borderless"
                        styles={{ body: { padding: 20 } }}
                    >
                    <Title level={4} style={{ marginTop: 0 }}>
                        {isEnterpriseMode ? "Сводка по цехам" : "Сводка по участкам"}
                    </Title>
                    <div className="analytics-form__table-shell">
                        <Table<SummaryRow>
                            rowKey="key"
                            loading={isInitialLoading}
                            columns={summaryColumns}
                            dataSource={pagedSummary}
                            pagination={false}
                            scroll={{ x: groupType === "workshop" ? 1080 : 1160 }}
                            onRow={(record) =>
                                isEnterpriseMode && workshopOptions.some((option) => option.label === record.name)
                                    ? {
                                          onClick: () => handleSummaryRowClick(record),
                                          style: { cursor: "pointer" },
                                      }
                                    : {}
                            }
                            locale={{ emptyText: "Нет данных за выбранный период" }}
                        />
                    </div>
                    <div className="analytics-form__table-footer">
                        <Text type="secondary">
                            Показано {pagedSummary.length} из {summaryRows.length}
                        </Text>
                        <Pagination
                            current={summaryPage}
                            pageSize={SUMMARY_PAGE_SIZE}
                            total={summaryRows.length}
                            onChange={setSummaryPage}
                        />
                    </div>
                    </Card>
                </Col>
            </Row>

            <Card className="analytics-form__table-card" variant="borderless" styles={{ body: { padding: 20 } }}>
                <Title level={4} style={{ marginTop: 0 }}>
                    Неопознанные циклы
                </Title>
                <div className="analytics-form__table-shell">
                    {isInitialLoading ? (
                        <div className="analytics-form__empty-wrap">
                            <Spin size="large" />
                        </div>
                    ) : pagedUnknown.length ? (
                        <Table<UnknownCycleRow>
                            rowKey="key"
                            columns={unknownColumns}
                            dataSource={pagedUnknown}
                            pagination={false}
                            scroll={{ x: 980 }}
                        />
                    ) : (
                        <div className="analytics-form__empty-wrap">
                            <Empty description="Неопознанные циклы за выбранный период не найдены" />
                        </div>
                    )}
                </div>
                <div className="analytics-form__table-footer">
                    <Text type="secondary">
                        Показано {pagedUnknown.length} из {unknownRows.length}
                    </Text>
                    <Pagination
                        current={unknownPage}
                        pageSize={UNKNOWN_PAGE_SIZE}
                        total={unknownRows.length}
                        onChange={setUnknownPage}
                    />
                </div>
            </Card>
            <Modal
                open={isExportModalOpen}
                onCancel={handleCloseExportModal}
                footer={null}
                width={920}
                centered
                destroyOnHidden
                className="analytics-form__export-modal"
            >
                <div className="analytics-form__export-modal-layout">
                    <div className="analytics-form__export-modal-art">
                        <div className="analytics-form__export-modal-badge">Отчёт</div>
                        <Title level={3} style={{ color: "#ffffff", margin: 0 }}>
                            {isEnterpriseMode ? "Экспорт по предприятию" : "Экспорт по цеху"}
                        </Title>
                        <Text className="analytics-form__export-modal-art-text">
                            Выберите формат выгрузки. Сейчас доступен PDF, остальные форматы можно будет включить позже.
                        </Text>
                        <div className="analytics-form__export-modal-illustration" />
                    </div>

                    <div className="analytics-form__export-modal-content">
                        <div className="analytics-form__export-modal-header">
                            <Title level={4} style={{ margin: 0 }}>
                                Экспорт отчёта
                            </Title>
                            <Text type="secondary">
                                В отчёт попадут текущие фильтры аналитики и выбранный период.
                            </Text>
                        </div>

                        <Divider style={{ margin: "0 0 20px" }} />

                        <div className="analytics-form__export-field">
                            <Text className="analytics-form__export-label">Тип отчёта:</Text>
                            <div className="analytics-form__export-static-field">
                                <FileTextOutlined />
                                <span>{reportTypeLabel}</span>
                            </div>
                        </div>

                        <div className="analytics-form__export-field">
                            <Text className="analytics-form__export-label">Формат:</Text>
                            <Radio.Group
                                value={reportFormat}
                                onChange={(event) => setReportFormat(event.target.value as ReportFormat)}
                                className="analytics-form__export-radio-group"
                            >
                                <Space direction="vertical" size={12}>
                                    {REPORT_FORMAT_OPTIONS.map((option) => (
                                        <Radio key={option.value} value={option.value}>
                                            {option.label}
                                        </Radio>
                                    ))}
                                </Space>
                            </Radio.Group>
                        </div>

                        <div className="analytics-form__export-field">
                            <Text className="analytics-form__export-label">Период:</Text>
                            <div className="analytics-form__export-static-field">
                                <span>{dayjs(dateFrom).format("DD.MM.YYYY")} — {dayjs(dateTo).format("DD.MM.YYYY")}</span>
                            </div>
                        </div>

                        <div className="analytics-form__export-actions">
                            <Button onClick={handleCloseExportModal} disabled={exportReportMutation.isPending}>
                                Отмена
                            </Button>
                            <Button
                                type="primary"
                                icon={<DownloadOutlined />}
                                onClick={() => handleExport(reportFormat)}
                                loading={exportReportMutation.isPending}
                                disabled={exportReportMutation.isPending}
                            >
                                {exportReportMutation.isPending ? "Формирование..." : "Скачать PDF"}
                            </Button>
                        </div>
                    </div>
                </div>
            </Modal>
        </motion.div>
    )
}

export default AnalyticsForm
