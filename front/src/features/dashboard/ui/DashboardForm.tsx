import { useEffect, useMemo, useRef } from "react";
import { Card, Col, Row, Typography } from "antd";
import { motion } from "framer-motion";
import { LineChartOutlined, ThunderboltOutlined, ToolOutlined, WarningOutlined } from "@ant-design/icons";
import { Chart } from "@antv/g2";
import { useQuery } from "@tanstack/react-query";
import CardInfo from "@/features/dashboard/ui/CardInfo";
import { dashboardQueryKeys } from "@/features/dashboard/queryKeys.ts";
import { getInfoDashboards } from "@/features/dashboard/api.ts";
import { ProblemEquipmentCard } from "@/features/dashboard/ui/ProblemEquipmentCard.tsx";

const { Text, Title } = Typography;

type EquipmentStateItem = {
    item: string;
    count: number;
    devices: number;
};

const cardsBase = [
    {
        key: "devices",
        title: "\u0423\u0441\u0442\u0440\u043e\u0439\u0441\u0442\u0432\u0430 \u043e\u043d\u043b\u0430\u0439\u043d",
        value: 12,
        icon: <ThunderboltOutlined />,
        accentBg: "#dbeafe",
        accentColor: "#2563eb",
        extraText: "\u041f\u043e\u0434\u043a\u043b\u044e\u0447\u0435\u043d\u043e \u043a \u0441\u0438\u0441\u0442\u0435\u043c\u0435",
    },
    {
        key: "alerts",
        title: "\u0422\u0440\u0435\u0432\u043e\u0433\u0438",
        value: 3,
        icon: <WarningOutlined />,
        accentBg: "#fee2e2",
        accentColor: "#ef4444",
        extraText: "\u0422\u0440\u0435\u0431\u0443\u044e\u0442 \u0432\u043d\u0438\u043c\u0430\u043d\u0438\u044f",
    },
    {
        key: "machines",
        title: "\u0412\u0441\u0435\u0433\u043e \u043e\u0431\u043e\u0440\u0443\u0434\u043e\u0432\u0430\u043d\u0438\u044f",
        value: 8,
        icon: <ToolOutlined />,
        accentBg: "#dcfce7",
        accentColor: "#16a34a",
        extraText: "\u0414\u043e\u0431\u0430\u0432\u043b\u0435\u043d\u043e \u0432 \u0441\u0438\u0441\u0442\u0435\u043c\u0443",
    },
    {
        key: "anomalies",
        title: "\u041d\u0435\u043e\u043f\u043e\u0437\u043d\u0430\u043d\u043d\u044b\u0435 \u0446\u0438\u043a\u043b\u044b",
        value: 5,
        icon: <LineChartOutlined />,
        accentBg: "#fde68a",
        accentColor: "#ca8a04",
        extraText: "\u0417\u0430 \u043f\u043e\u0441\u043b\u0435\u0434\u043d\u0438\u0435 24 \u0447",
        highlighted: true,
    },
];

const chartDataDefault: EquipmentStateItem[] = [
    {
        item: "\u0420\u0430\u0431\u043e\u0442\u0430",
        count: 50,
        devices: 6,
    },
    {
        item: "\u041f\u0440\u043e\u0441\u0442\u043e\u0439",
        count: 25,
        devices: 3,
    },
    {
        item: "\u041e\u0444\u043b\u0430\u0439\u043d",
        count: 25,
        devices: 3,
    },
];

const STATUS_COLORS: Record<string, string> = {
    "\u0412 \u0440\u0430\u0431\u043e\u0442\u0435": "#5B8FF9",
    "\u041f\u0440\u043e\u0441\u0442\u043e\u0439": "#61DDAA",
    "\u041d\u0435\u0442 \u0441\u0432\u044f\u0437\u0438": "#65789B",
    "\u041d\u0435\u0442 \u0434\u0430\u043d\u043d\u044b\u0445": "#f59e0b",
};

function getStatusColor(name: string, index: number) {
    const key = name.trim().toLowerCase();
    if (key.includes("\u043f\u0440\u043e\u0441\u0442\u043e\u0439")) return STATUS_COLORS["\u041f\u0440\u043e\u0441\u0442\u043e\u0439"];
    if (key.includes("\u0440\u0430\u0431\u043e\u0442")) return STATUS_COLORS["\u0412 \u0440\u0430\u0431\u043e\u0442\u0435"];
    if (key.includes("\u0441\u0432\u044f\u0437")) return STATUS_COLORS["\u041d\u0435\u0442 \u0441\u0432\u044f\u0437\u0438"];
    if (key.includes("\u0434\u0430\u043d")) return STATUS_COLORS["\u041d\u0435\u0442 \u0434\u0430\u043d\u043d\u044b\u0445"];
    const fallback = ["#5B8FF9", "#61DDAA", "#65789B", "#f59e0b", "#ef4444"];
    return fallback[index % fallback.length];
}

export function DashboardForm() {
    const { data: dashboardInfo = [] } = useQuery({
        queryKey: dashboardQueryKeys.info(),
        queryFn: getInfoDashboards,
        staleTime: 60_000,
        gcTime: 10 * 60_000,
        refetchOnWindowFocus: false,
    });
    const dashboardInfoItem = dashboardInfo[0];
    const donutChartRef = useRef<HTMLDivElement | null>(null);

    const cards = useMemo(
        () => [
            { ...cardsBase[0], value: dashboardInfoItem?.countConnect ?? 0 },
            { ...cardsBase[1], value: dashboardInfoItem?.warning ?? 0 },
            { ...cardsBase[2], value: dashboardInfoItem?.countMachines ?? 0 },
            { ...cardsBase[3], value: dashboardInfoItem?.unknownCycles ?? 0 },
        ],
        [dashboardInfoItem]
    );

    const chartData = useMemo<EquipmentStateItem[]>(() => {
        if (!dashboardInfoItem) return chartDataDefault;
        return dashboardInfoItem.statusDistribution.map((status) => ({
            item: status.name,
            count: status.count,
            devices: status.count,
        }));
    }, [dashboardInfoItem]);

    const pageTransition = {
        duration: 0.55,
        ease: [0.22, 1, 0.36, 1] as const,
    };

    useEffect(() => {
        if (!donutChartRef.current) return;

        const chart = new Chart({
            container: donutChartRef.current,
            autoFit: true,
            height: 280,
            padding: 0,
        });

        chart.coordinate({
            type: "theta",
            outerRadius: 0.9,
            innerRadius: 0.68,
        });

        chart
            .interval()
            .data(chartData)
            .transform({ type: "stackY" })
            .encode("y", "count")
            .encode("color", "item")
            .scale("color", {
                domain: chartData.map((item) => item.item),
                range: chartData.map((item, index) => getStatusColor(item.item, index)),
            })
            .legend(false)
            .style("radius", 8)
            .style("stroke", "#ffffff")
            .style("lineWidth", 3);

        chart.render();

        return () => {
            chart.destroy();
        };
    }, [chartData]);

    return (
        <motion.div
            initial={{ opacity: 0, y: 22 }}
            animate={{ opacity: 1, y: 0 }}
            transition={pageTransition}
        >
            <Row gutter={[20, 20]} align="stretch">
                <Col xs={24} xl={10} style={{ display: "flex" }}>
                    <motion.div
                        initial={{ opacity: 0, x: -18 }}
                        animate={{ opacity: 1, x: 0 }}
                        transition={{ ...pageTransition, delay: 0.1 }}
                        style={{ width: "100%" }}
                    >
                        <Row gutter={[20, 20]} style={{ width: "100%", height: "100%" }}>
                            {cards.map((card, index) => (
                                <Col xs={24} sm={12} key={card.key}>
                                    <motion.div
                                        initial={{ opacity: 0, y: 14, scale: 0.98 }}
                                        animate={{ opacity: 1, y: 0, scale: 1 }}
                                        transition={{ ...pageTransition, delay: 0.18 + index * 0.07 }}
                                        style={{ height: "100%" }}
                                    >
                                        <CardInfo {...card} />
                                    </motion.div>
                                </Col>
                            ))}
                        </Row>
                    </motion.div>
                </Col>

                <Col xs={24} xl={14} style={{ display: "flex" }}>
                    <motion.div
                        initial={{ opacity: 0, x: 18 }}
                        animate={{ opacity: 1, x: 0 }}
                        transition={{ ...pageTransition, delay: 0.16 }}
                        style={{ width: "100%" }}
                    >
                        <Card
                            variant="borderless"
                            style={{
                                width: "100%",
                                height: "100%",
                                borderRadius: 20,
                                boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)",
                            }}
                            styles={{ body: { padding: 24 } }}
                        >
                            <div style={{ marginBottom: 16 }}>
                                <Title level={4} style={{ margin: 0 }}>
                                    {"\u0421\u043e\u0441\u0442\u043e\u044f\u043d\u0438\u0435 \u043e\u0431\u043e\u0440\u0443\u0434\u043e\u0432\u0430\u043d\u0438\u044f"}
                                </Title>
                                <Text style={{ color: "#6b7280" }}>
                                    {"\u0420\u0430\u0441\u043f\u0440\u0435\u0434\u0435\u043b\u0435\u043d\u0438\u0435 \u0442\u0435\u043a\u0443\u0449\u0438\u0445 \u0441\u043e\u0441\u0442\u043e\u044f\u043d\u0438\u0439"}
                                </Text>
                            </div>

                            <div
                                style={{
                                    display: "grid",
                                    gridTemplateColumns: "minmax(300px, 360px) 1fr",
                                    gap: 20,
                                    alignItems: "center",
                                }}
                            >
                                <div
                                    style={{
                                        width: "100%",
                                        display: "grid",
                                        placeItems: "center",
                                    }}
                                >
                                    <div
                                        style={{
                                            position: "relative",
                                            width: "min(100%, 320px)",
                                            height: 280,
                                        }}
                                    >
                                        <div
                                            ref={donutChartRef}
                                            style={{
                                                width: "100%",
                                                height: "100%",
                                            }}
                                        />

                                        <div
                                            style={{
                                                position: "absolute",
                                                inset: 0,
                                                display: "flex",
                                                alignItems: "center",
                                                justifyContent: "center",
                                                pointerEvents: "none",
                                            }}
                                        >
                                            <div style={{ textAlign: "center" }}>
                                                <div
                                                    style={{
                                                        fontSize: 28,
                                                        fontWeight: 700,
                                                        color: "#111827",
                                                        lineHeight: 1,
                                                    }}
                                                >
                                                    {(dashboardInfoItem?.countConnect ?? 0)}/{(dashboardInfoItem?.countMachines ?? 0)}
                                                </div>
                                                <div
                                                    style={{
                                                        marginTop: 6,
                                                        fontSize: 13,
                                                        color: "#6b7280",
                                                    }}
                                                >
                                                    {"\u0443\u0441\u0442\u0440\u043e\u0439\u0441\u0442\u0432 \u043e\u043d\u043b\u0430\u0439\u043d"}
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </div>

                                <div
                                    style={{
                                        display: "flex",
                                        flexDirection: "column",
                                        gap: 14,
                                    }}
                                >
                                    {chartData.map((item, index) => {
                                        const color = getStatusColor(item.item, index);
                                        const devicesMap = chartData.map((x) => x.devices);

                                        return (
                                            <motion.div
                                                initial={{ opacity: 0, x: 16 }}
                                                animate={{ opacity: 1, x: 0 }}
                                                transition={{ ...pageTransition, delay: 0.24 + index * 0.06 }}
                                                whileHover={{
                                                    scale: 1.03,
                                                    y: -5,
                                                    boxShadow: "0 12px 22px rgba(15, 23, 42, 0.12)",
                                                }}
                                                whileTap={{ scale: 0.99 }}
                                                key={item.item}
                                                style={{
                                                    border: "1px solid #eef2f7",
                                                    borderRadius: 16,
                                                    padding: "14px 16px",
                                                    background: "#fff",
                                                    cursor: "pointer",
                                                }}
                                            >
                                                <div
                                                    style={{
                                                        display: "flex",
                                                        alignItems: "center",
                                                        justifyContent: "space-between",
                                                        gap: 16,
                                                        marginBottom: 6,
                                                    }}
                                                >
                                                    <div
                                                        style={{
                                                            display: "flex",
                                                            alignItems: "center",
                                                            gap: 10,
                                                            minWidth: 0,
                                                        }}
                                                    >
                                                        <span
                                                            style={{
                                                                width: 10,
                                                                height: 10,
                                                                borderRadius: "50%",
                                                                background: color,
                                                                display: "inline-block",
                                                                flexShrink: 0,
                                                            }}
                                                        />
                                                        <Text strong style={{ fontSize: 14 }}>
                                                            {item.item}
                                                        </Text>
                                                    </div>

                                                    <div
                                                        style={{
                                                            display: "flex",
                                                            alignItems: "center",
                                                            gap: 12,
                                                            flexShrink: 0,
                                                        }}
                                                    >
                                                        <Text style={{ color: "#6b7280", fontSize: 13 }}>
                                                            {devicesMap[index] ?? 0} {"\u0435\u0434."}
                                                        </Text>
                                                        <Text strong style={{ fontSize: 15 }}>
                                                            {item.count}%
                                                        </Text>
                                                    </div>
                                                </div>
                                            </motion.div>
                                        );
                                    })}
                                </div>
                            </div>
                        </Card>
                    </motion.div>
                </Col>

                <Col span={24}>
                    <motion.div
                        initial={{ opacity: 0, y: 20 }}
                        animate={{ opacity: 1, y: 0 }}
                        transition={{ ...pageTransition, delay: 0.22 }}
                    >
                        <ProblemEquipmentCard />
                    </motion.div>
                </Col>
            </Row>
        </motion.div>
    );
}
