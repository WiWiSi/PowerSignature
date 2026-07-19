import { Alert, Button, Card, Empty, Skeleton, Space, Table, Tag, Tooltip, Typography, theme } from "antd";
import type { ColumnsType } from "antd/es/table";
import { ReloadOutlined } from "@ant-design/icons";
import { useNavigate } from "react-router-dom";
import { useProblemEquipment, type ProblemEquipmentItem } from "@/features/dashboard/api.ts";

const { Text, Title } = Typography;

const DASH = "\u2014";
const BULLET = "\u2022";

function getStatusTagColor(statusName: string | null | undefined): string {
    switch ((statusName ?? "").trim()) {
        case "\u041d\u0435\u0442 \u0441\u0432\u044f\u0437\u0438":
        case "\u041d\u0435 \u043f\u043e\u0434\u043a\u043b\u044e\u0447\u0435\u043d\u043e":
            return "error";
        case "\u041d\u0443\u0436\u043d\u0430 \u043f\u0440\u043e\u0432\u0435\u0440\u043a\u0430":
            return "warning";
        case "\u041f\u0440\u043e\u0441\u0442\u043e\u0439":
            return "gold";
        case "\u041d\u0435\u0442 \u0434\u0430\u043d\u043d\u044b\u0445":
        case "\u041d\u0435\u0442 \u0430\u043a\u0442\u0443\u0430\u043b\u044c\u043d\u043e\u0433\u043e \u0441\u0442\u0430\u0442\u0443\u0441\u0430":
            return "default";
        default:
            return "default";
    }
}

function formatConfidence(value: number | null): string {
    if (value === null) return DASH;
    if (value <= 1) return `${Math.round(value * 100)}%`;
    return `${value.toFixed(1)}%`;
}

function getPriorityMeta(priority: number): { label: string; color: "error" | "warning" | "default" } {
    if (priority <= 2) return { label: "\u041a\u0440\u0438\u0442\u0438\u0447\u043d\u043e", color: "error" };
    if (priority <= 5) return { label: "\u0412\u043d\u0438\u043c\u0430\u043d\u0438\u0435", color: "warning" };
    return { label: "\u041a\u043e\u043d\u0442\u0440\u043e\u043b\u044c", color: "default" };
}

function buildEquipmentMeta(record: ProblemEquipmentItem): string {
    return [record.inventoryNumber, record.typeName].filter(Boolean).join(` ${BULLET} `);
}

export function ProblemEquipmentCard() {
    const navigate = useNavigate();
    const {
        token: { colorTextSecondary },
    } = theme.useToken();
    const {
        data: items = [],
        isLoading,
        isError,
        isFetching,
        refetch,
    } = useProblemEquipment();

    const columns: ColumnsType<ProblemEquipmentItem> = [
        {
            title: "\u041e\u0431\u043e\u0440\u0443\u0434\u043e\u0432\u0430\u043d\u0438\u0435",
            dataIndex: "machineName",
            key: "machineName",
            sorter: (a, b) => a.machineName.localeCompare(b.machineName, "ru"),
            width: 260,
            render: (_value, record) => {
                const meta = buildEquipmentMeta(record);

                return (
                    <Space direction="vertical" size={0}>
                        <Text strong>{record.machineName}</Text>
                        {meta ? (
                            <Text type="secondary" style={{ fontSize: 12 }}>
                                {meta}
                            </Text>
                        ) : null}
                    </Space>
                );
            },
        },
        {
            title: "\u0426\u0435\u0445 / \u0443\u0447\u0430\u0441\u0442\u043e\u043a",
            key: "location",
            width: 220,
            render: (_value, record) => (
                <Space direction="vertical" size={0}>
                    <Text strong>{record.workshopName}</Text>
                    <Text type="secondary" style={{ fontSize: 12 }}>
                        {record.sectionName}
                    </Text>
                </Space>
            ),
        },
        {
            title: "\u0421\u0442\u0430\u0442\u0443\u0441",
            dataIndex: "statusName",
            key: "statusName",
            width: 160,
            render: (value: string) => (
                <Tag color={getStatusTagColor(value)} style={{ borderRadius: 999, paddingInline: 10, fontWeight: 500 }}>
                    {value}
                </Tag>
            ),
        },
        {
            title: "\u041f\u0440\u043e\u0431\u043b\u0435\u043c\u0430",
            dataIndex: "problemReason",
            key: "problemReason",
            ellipsis: { showTitle: false },
            render: (value: string) => (
                <Tooltip title={value}>
                    <Text>{value}</Text>
                </Tooltip>
            ),
        },
        {
            title: "\u0414\u043b\u0438\u0442\u0435\u043b\u044c\u043d\u043e\u0441\u0442\u044c",
            dataIndex: "durationText",
            key: "durationText",
            width: 140,
            sorter: (a, b) => (a.durationSec ?? -1) - (b.durationSec ?? -1),
            render: (value: string | null) => value ?? DASH,
        },
        {
            title: "Confidence",
            dataIndex: "confidence",
            key: "confidence",
            width: 120,
            render: (value: number | null) => formatConfidence(value),
        },
        {
            title: "\u041f\u0440\u0438\u043e\u0440\u0438\u0442\u0435\u0442",
            dataIndex: "priority",
            key: "priority",
            width: 130,
            sorter: (a, b) => a.priority - b.priority,
            render: (value: number) => {
                const meta = getPriorityMeta(value);
                return (
                    <Tag color={meta.color} style={{ borderRadius: 999, paddingInline: 10, fontWeight: 500 }}>
                        {meta.label}
                    </Tag>
                );
            },
        },
    ];

    return (
        <Card
            variant="borderless"
            style={{
                borderRadius: 20,
                boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)",
            }}
            styles={{ body: { padding: 24 } }}
        >
            <div
                style={{
                    display: "flex",
                    justifyContent: "space-between",
                    alignItems: "flex-start",
                    gap: 16,
                    flexWrap: "wrap",
                    marginBottom: 20,
                }}
            >
                <div>
                    <Title level={4} style={{ margin: 0 }}>
                        {"\u041e\u0431\u043e\u0440\u0443\u0434\u043e\u0432\u0430\u043d\u0438\u0435, \u0442\u0440\u0435\u0431\u0443\u044e\u0449\u0435\u0435 \u0432\u043d\u0438\u043c\u0430\u043d\u0438\u044f"}
                    </Title>
                    <Text type="secondary">
                        {"\u0421\u043f\u0438\u0441\u043e\u043a \u0441\u0442\u0430\u043d\u043a\u043e\u0432 \u0441 \u043f\u043e\u0442\u0435\u0440\u0435\u0439 \u0441\u0432\u044f\u0437\u0438, \u0434\u043e\u043b\u0433\u0438\u043c \u043f\u0440\u043e\u0441\u0442\u043e\u0435\u043c, \u043d\u0438\u0437\u043a\u043e\u0439 \u0434\u043e\u0441\u0442\u043e\u0432\u0435\u0440\u043d\u043e\u0441\u0442\u044c\u044e \u0438\u043b\u0438 \u043d\u0435\u043e\u043f\u043e\u0437\u043d\u0430\u043d\u043d\u044b\u043c\u0438 \u0446\u0438\u043a\u043b\u0430\u043c\u0438."}
                    </Text>
                </div>

                <Space wrap>
                    <Button onClick={() => navigate("/monitoring")}>
                        {"\u041f\u0435\u0440\u0435\u0439\u0442\u0438 \u0432 \u043c\u043e\u043d\u0438\u0442\u043e\u0440\u0438\u043d\u0433"}
                    </Button>
                    <Button icon={<ReloadOutlined />} loading={isFetching && !isLoading} onClick={() => void refetch()}>
                        {"\u041e\u0431\u043d\u043e\u0432\u0438\u0442\u044c"}
                    </Button>
                </Space>
            </div>

            {isError ? (
                <Alert
                    type="error"
                    showIcon
                    message={"\u041d\u0435 \u0443\u0434\u0430\u043b\u043e\u0441\u044c \u0437\u0430\u0433\u0440\u0443\u0437\u0438\u0442\u044c \u043f\u0440\u043e\u0431\u043b\u0435\u043c\u043d\u043e\u0435 \u043e\u0431\u043e\u0440\u0443\u0434\u043e\u0432\u0430\u043d\u0438\u0435"}
                    action={
                        <Button size="small" onClick={() => void refetch()}>
                            {"\u041f\u043e\u0432\u0442\u043e\u0440\u0438\u0442\u044c"}
                        </Button>
                    }
                />
            ) : isLoading ? (
                <Skeleton active paragraph={{ rows: 8 }} />
            ) : items.length === 0 ? (
                <Empty
                    image={Empty.PRESENTED_IMAGE_SIMPLE}
                    description={
                        <Space direction="vertical" size={0}>
                            <Text strong>{"\u041f\u0440\u043e\u0431\u043b\u0435\u043c\u043d\u043e\u0435 \u043e\u0431\u043e\u0440\u0443\u0434\u043e\u0432\u0430\u043d\u0438\u0435 \u043d\u0435 \u043e\u0431\u043d\u0430\u0440\u0443\u0436\u0435\u043d\u043e"}</Text>
                            <Text type="secondary">{"\u0417\u0430\u0444\u0438\u043a\u0441\u0438\u0440\u043e\u0432\u0430\u043d\u043d\u044b\u0445 \u043f\u0440\u043e\u0431\u043b\u0435\u043c \u043f\u043e \u0434\u043e\u0441\u0442\u0443\u043f\u043d\u043e\u043c\u0443 \u043e\u0431\u043e\u0440\u0443\u0434\u043e\u0432\u0430\u043d\u0438\u044e \u043d\u0435\u0442."}</Text>
                        </Space>
                    }
                />
            ) : (
                <Table<ProblemEquipmentItem>
                    rowKey={(record) => `${record.machineId}-${record.problemType}-${record.statusStartedAt ?? "na"}`}
                    columns={columns}
                    dataSource={items}
                    loading={isFetching && !isLoading}
                    pagination={items.length > 10 ? { pageSize: 10, hideOnSinglePage: true } : false}
                    size="middle"
                    scroll={{ x: 1100 }}
                    footer={() => (
                        <Text type="secondary" style={{ color: colorTextSecondary }}>
                            {"\u041f\u043e\u043a\u0430\u0437\u0430\u043d\u043e"} {items.length} {"\u0437\u0430\u043f\u0438\u0441\u0435\u0439"}
                        </Text>
                    )}
                />
            )}
        </Card>
    );
}
