import { useEffect, useMemo, useState } from "react";
import { Alert, Card, Col, Input, Pagination, Progress, Row, Select, Space, Statistic, Table, Tag, Typography, theme } from "antd";
import type { ColumnsType } from "antd/es/table";
import { CheckCircleOutlined, ClockCircleOutlined,  SearchOutlined, WarningOutlined } from "@ant-design/icons";
import { CartesianGrid, Line, LineChart, ResponsiveContainer, XAxis, YAxis } from "recharts";
import { createSignatureSocket, type CurrentSignature, getMonitoringRegister, mapMonitoringRegister, type MonitoringStatus, type MonitoringTableItem, type SignatureSampleMessage, type SignalPoint } from "@/features/monitoring/api";
import { motion } from "framer-motion";
import { getAccessToken, setAccessToken } from "@/shared/lib/storage";
import { isTokenExpired } from "@/shared/lib/jwt";
import { refresh } from "@/features/auth/api";

const { Text, Title } = Typography;
const DEFAULT_PAGE_SIZE = 4;
const MAX_SIGNATURE_POINTS = 300;
const SIGNATURE_LINE_COLOR = "#2563eb";

type SignalChartProps = { data: SignalPoint[]; height?: number };
type MonitoringStatusMessage = {
  type: "status";
  equipmentId: string;
  statusName: string | null;
  changedAt: string;
};

type SocketMessage = SignatureSampleMessage | MonitoringStatusMessage;

function isStatusMessage(message: SocketMessage): message is MonitoringStatusMessage {
  return "type" in message && message.type === "status";
}

function isSignatureMessage(message: SocketMessage): message is SignatureSampleMessage {
  return "amp" in message && "sample" in message;
}

function mapSocketStatusName(statusName: string | null): MonitoringStatus {
  const normalizedStatus = statusName?.trim();

  if (!normalizedStatus) return "needs_check";
  if (normalizedStatus === "В работе") return "online";
  if (normalizedStatus === "Простой") return "warning";
  if (normalizedStatus === "Нет связи" || normalizedStatus === "Нет сигнала") return "offline";

  return "needs_check";
}

const statusMeta: Record<MonitoringStatus, { label: string; color: "success" | "warning" | "error" | "default"; icon: React.ReactNode }> = {
  online: { label: "В работе", color: "success", icon: <CheckCircleOutlined /> },
  warning: { label: "Простой", color: "warning", icon: <ClockCircleOutlined /> },
  offline: { label: "Нет связи", color: "error", icon: <WarningOutlined /> },
  needs_check: { label: "Нужна проверка", color: "default", icon: <WarningOutlined /> },
};

function formatDateTime(value: string | null | undefined): string {
  if (!value) return "Неизвестно";
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return "Неизвестно";
  return new Intl.DateTimeFormat("ru-RU", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" }).format(d);
}

function SignalChart({ data, height = 220 }: SignalChartProps) {
  const chartData = useMemo(() => {
    return data.map((point, index) => ({
      sample: index,
      amp: point.amp,
    }));
  }, [data]);

  const yDomain = useMemo<[number, number]>(() => {
    if (chartData.length === 0) return [-1, 1];

    const values = chartData.map((point) => point.amp);
    const min = Math.min(...values);
    const max = Math.max(...values);
    const span = Math.max(max - min, 0.2);
    const padding = span * 0.12;

    return [
      min - padding,
      max + padding,
    ];
  }, [chartData]);

  return (
    <div style={{ width: "100%", height }}>
      <ResponsiveContainer width="100%" height="100%">
        <LineChart data={chartData} margin={{ top: 8, right: 12, bottom: 8, left: 4 }}>
          <CartesianGrid stroke="#f1f5f9" strokeDasharray="2 2" />
          <XAxis dataKey="sample" type="number" domain={[0, MAX_SIGNATURE_POINTS - 1]} hide />
          <YAxis type="number" domain={yDomain} width={52} />
          <Line
            type="linear"
            dataKey="amp"
            stroke={SIGNATURE_LINE_COLOR}
            strokeWidth={2}
            dot={false}
            isAnimationActive={false}
            connectNulls
          />
        </LineChart>
      </ResponsiveContainer>
    </div>
  );
}

const MonitoringForm = () => {
  const [equipment, setEquipment] = useState<MonitoringTableItem[]>([]);
  const [selectedEquipmentId, setSelectedEquipmentId] = useState<string | null>(null);
  const [statusFilter, setStatusFilter] = useState<MonitoringStatus | "all">("all");
  const [shopFilter, setShopFilter] = useState<string>("all");
  const [searchValue, setSearchValue] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [signature, setSignature] = useState<CurrentSignature | null>(null);
  const [equipmentPage, setEquipmentPage] = useState(1);
  const [equipmentPageSize, setEquipmentPageSize] = useState(DEFAULT_PAGE_SIZE);

  useEffect(() => {
    let cancelled = false;
    const load = async () => {
      try {
        setLoading(true);
        setError(null);
        const rows = await getMonitoringRegister();
        const mapped = mapMonitoringRegister(rows);
        if (!cancelled) {
          setEquipment(mapped);
          setSelectedEquipmentId((current) => current ?? mapped[0]?.id ?? null);
        }
      } catch {
        if (!cancelled) setError("Не удалось загрузить реестр оборудования");
      } finally {
        if (!cancelled) setLoading(false);
      }
    };
    void load();
    return () => {
      cancelled = true;
    };
  }, []);

  const { token: { colorTextSecondary, colorBorderSecondary } } = theme.useToken();

  const shops = useMemo(() => Array.from(new Set(equipment.map((item) => item.shop))), [equipment]);

  const filteredEquipment = useMemo(() => {
    const search = searchValue.trim().toLowerCase();
    return equipment.filter((item) => {
      const statusMatched = statusFilter === "all" || item.status === statusFilter;
      const shopMatched = shopFilter === "all" || item.shop === shopFilter;
      const searchMatched = search.length === 0 || item.name.toLowerCase().includes(search) || item.type.toLowerCase().includes(search) || item.shop.toLowerCase().includes(search) || (item.sectionName ?? "").toLowerCase().includes(search);
      return statusMatched && shopMatched && searchMatched;
    });
  }, [equipment, searchValue, shopFilter, statusFilter]);

  useEffect(() => { setEquipmentPage(1); }, [searchValue, shopFilter, statusFilter]);
  useEffect(() => {
    const maxPage = Math.max(1, Math.ceil(filteredEquipment.length / equipmentPageSize));
    if (equipmentPage > maxPage) setEquipmentPage(maxPage);
  }, [equipmentPage, equipmentPageSize, filteredEquipment.length]);

  const pagedEquipment = useMemo(() => {
    const start = (equipmentPage - 1) * equipmentPageSize;
    return filteredEquipment.slice(start, start + equipmentPageSize);
  }, [equipmentPage, equipmentPageSize, filteredEquipment]);

  const selectedEquipment = useMemo(() => equipment.find((item) => item.id === selectedEquipmentId) ?? filteredEquipment[0], [equipment, filteredEquipment, selectedEquipmentId]);
  const selectedEquipmentKey = selectedEquipment?.id ?? null;

  useEffect(() => {
    if (!selectedEquipmentKey) {
      setSignature(null);
      return;
    }

    let socket: WebSocket | null = null;
    let reconnectTimer: ReturnType<typeof setTimeout> | null = null;
    let isDisposed = false;

    const normalizeKey = (value: string | null | undefined) => value?.trim().toLowerCase() ?? "";
    const selectedKeys = new Set(
      [selectedEquipment?.uid]
        .map(normalizeKey)
        .filter((value) => value.length > 0)
    );

    const connect = async () => {
      if (isDisposed) return;
      try {
        const token = getAccessToken();
        if (isTokenExpired(token)) {
          const data = await refresh();
          setAccessToken(data.accessToken);
        }
        socket = createSignatureSocket("*");
      } catch {
        reconnectTimer = setTimeout(connect, 1500);
        return;
      }

      socket.onmessage = (event) => {
        try {
          const message = JSON.parse(event.data) as SocketMessage;

          if (isStatusMessage(message)) {
            const targetEquipmentKey = normalizeKey(message.equipmentId);
            setEquipment((prev) => prev.map((item) => (
              normalizeKey(item.uid) === targetEquipmentKey || normalizeKey(item.id) === targetEquipmentKey
                ? {
                    ...item,
                    status: mapSocketStatusName(message.statusName),
                    lastSignalAt: message.changedAt ?? item.lastSignalAt,
                  }
                : item
            )));
            return;
          }

          if (!isSignatureMessage(message)) return;
          if (!Number.isFinite(message.amp) || !Number.isFinite(message.sample)) return;
          const isSelected = selectedKeys.has(normalizeKey(message.equipmentId));
          if (!isSelected) return;
          setSignature((prev) => {
            const isSameEquipment = prev?.equipmentId === message.equipmentId;
            const needReset = !isSameEquipment || (prev?.points.length ?? 0) === 0;

            const nextPoints = needReset
              ? [{ sample: message.sample, amp: message.amp }]
              : [...(prev?.points ?? []), { sample: message.sample, amp: message.amp }];

            const trimmedPoints = nextPoints.length > MAX_SIGNATURE_POINTS ? nextPoints.slice(nextPoints.length - MAX_SIGNATURE_POINTS) : nextPoints;

            return {
              equipmentId: message.equipmentId,
              activeProgram: message.activeProgram,
              confidence: message.confidence,
              sampledAt: message.sampledAt,
              points: trimmedPoints,
            };
          });
        } catch {
          // ignore malformed frame
        }
      };

      socket.onerror = () => socket?.close();
      socket.onclose = () => {
        if (isDisposed) return;
        reconnectTimer = setTimeout(connect, 1500);
      };
    };

    setSignature(null);
    void connect();

    return () => {
      isDisposed = true;
      if (reconnectTimer) clearTimeout(reconnectTimer);
      if (socket && socket.readyState === WebSocket.OPEN) socket.close();
    };
  }, [selectedEquipment?.uid, selectedEquipmentKey]);

  const equipmentColumns: ColumnsType<MonitoringTableItem> = [
    {
      title: "Оборудование",
      dataIndex: "name",
      key: "name",
      width: 240,
      render: (value: string, record) => (
        <Space direction="vertical" size={0}>
          <Text strong>{value}</Text>
          <Text type="secondary" style={{ fontSize: 12 }}>
            {record.shop}{record.sectionName ? ` • ${record.sectionName}` : ""}
          </Text>
        </Space>
      ),
    },
    {
      title: "Статус",
      dataIndex: "status",
      key: "status",
      width: 220,
      render: (status: MonitoringStatus) => {
        const config = statusMeta[status];
        return <Tag icon={config.icon} color={config.color} style={{ borderRadius: 999, paddingInline: 10, fontWeight: 500 }}>{config.label}</Tag>;
      },
    },
    { title: "Тип", dataIndex: "type", key: "type", width: 140, ellipsis: true },
    {
      title: "Контроллер",
      dataIndex: "controllerId",
      key: "controller",
      width: 170,
      render: (_value: string, record) => (
        <Space direction="vertical" size={0}>
          <Text>{record.controllerId}</Text>
          <Text type="secondary" style={{ fontSize: 12 }}>{record.controllerIp}</Text>
        </Space>
      ),
    },
    {
      title: "Последняя активность",
      dataIndex: "lastSignalAt",
      key: "lastSignalAt",
      width: 190,
      render: (value: string | null) => <Text style={{ fontVariantNumeric: "tabular-nums" }}>{formatDateTime(value)}</Text>,
    },
  ];

  const workingCount = equipment.filter((item) => item.status === "online").length;
  const idleCount = equipment.filter((item) => item.status === "warning").length;
  const offlineCount = equipment.filter((item) => item.status === "offline").length;
  const needsCheckCount = equipment.filter((item) => item.status === "needs_check").length;

  const pageTransition = { duration: 0.55, ease: [0.22, 1, 0.36, 1] as const };

  return (
    <motion.div initial={{ opacity: 0, y: 22 }} animate={{ opacity: 1, y: 0 }} transition={pageTransition}>
      <motion.div initial={{ opacity: 0, y: 14 }} animate={{ opacity: 1, y: 0 }} transition={{ ...pageTransition, delay: 0.1 }}>
        <Row gutter={[18, 18]} style={{ marginBottom: 18 }}>
          <Col xs={24} md={12} xl={6}><Card variant="borderless" style={{ borderRadius: 20, boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)", background: "linear-gradient(135deg, rgba(16,185,129,0.15) 0%, rgba(255,255,255,0.95) 72%)" }}><Statistic title="В работе" value={workingCount} suffix="ед." /></Card></Col>
          <Col xs={24} md={12} xl={6}><Card variant="borderless" style={{ borderRadius: 20, boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)", background: "linear-gradient(135deg, rgba(245,158,11,0.14) 0%, rgba(255,255,255,0.95) 72%)" }}><Statistic title="Простой" value={idleCount} suffix="ед." /></Card></Col>
          <Col xs={24} md={12} xl={6}><Card variant="borderless" style={{ borderRadius: 20, boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)", background: "linear-gradient(135deg, rgba(239,68,68,0.15) 0%, rgba(255,255,255,0.95) 72%)" }}><Statistic title="Нет связи" value={offlineCount} suffix="ед." /></Card></Col>
          <Col xs={24} md={12} xl={6}><Card variant="borderless" style={{ borderRadius: 20, boxShadow: "0 8px 24px rgba(15, 23, 42, 0.06)", background: "linear-gradient(135deg, rgba(148,163,184,0.18) 0%, rgba(255,255,255,0.95) 72%)" }}><Statistic title="Нужна проверка" value={needsCheckCount} suffix="ед." /></Card></Col>
        </Row>
      </motion.div>

      <motion.div initial={{ opacity: 0, y: 18 }} animate={{ opacity: 1, y: 0 }} transition={{ ...pageTransition, delay: 0.2 }}>
        <Row gutter={[20, 20]} align="stretch">
          <Col xs={24} xl={16}>
            <Card variant="borderless" style={{ borderRadius: 24, boxShadow: "0 10px 28px rgba(15, 23, 42, 0.08)", border: "1px solid rgba(15, 23, 42, 0.06)", background: "linear-gradient(180deg, #ffffff 0%, #fbfdff 100%)", height: "100%" }} styles={{ body: { height: "100%", display: "flex", flexDirection: "column", gap: 14, padding: 20 } }}>
              <div><Title level={4} style={{ margin: 0 }}>Реестр оборудования</Title><Text style={{ color: colorTextSecondary }}>Статус, цех/участок и последнее время активности.</Text></div>

              <div style={{ display: "flex", gap: 10, flexWrap: "wrap", alignItems: "center" }}>
                <div style={{ flex: "2 1 420px", minWidth: 260 }}><Input allowClear value={searchValue} onChange={(event) => setSearchValue(event.target.value)} placeholder="Поиск по оборудованию, типу, цеху или участку" prefix={<SearchOutlined />} /></div>
                <div style={{ flex: "0 1 220px", minWidth: 180 }}><Select value={shopFilter} onChange={setShopFilter} style={{ width: "100%" }} options={[{ value: "all", label: "Все цеха" }, ...shops.map((shop) => ({ value: shop, label: shop }))]} /></div>
                <div style={{ flex: "0 1 260px", minWidth: 200 }}><Select value={statusFilter} onChange={setStatusFilter} style={{ width: "100%" }} options={[{ value: "all", label: "Все статусы" }, { value: "online", label: "В работе" }, { value: "warning", label: "Простой" }, { value: "offline", label: "Нет связи" }, { value: "needs_check", label: "Нужна проверка" }]} /></div>

              </div>

              {error && <Alert type="error" showIcon message={error} />}

              <div style={{ flex: 1, minHeight: 0, borderRadius: 16, border: "1px solid rgba(15, 23, 42, 0.08)", background: "#ffffff", boxShadow: "inset 0 1px 0 rgba(255,255,255,0.8), 0 4px 14px rgba(15, 23, 42, 0.04)", padding: 8 }}>
                <Table<MonitoringTableItem>
                  loading={loading}
                  rowKey="id"
                  columns={equipmentColumns}
                  dataSource={pagedEquipment}
                  pagination={false}
                  scroll={{ x: 980 }}
                  locale={{ emptyText: "Нет оборудования по выбранным фильтрам" }}
                  rowClassName={(record) => (record.id === selectedEquipmentKey ? "monitoring-selected-row" : "")}
                  onRow={(record) => ({ onClick: () => setSelectedEquipmentId(record.id), style: { cursor: "pointer" } })}
                />
              </div>

              <div style={{ borderTop: "1px solid rgba(5, 5, 5, 0.08)", paddingTop: 12, display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8, flexWrap: "wrap" }}>
                <Text style={{ color: colorTextSecondary }}>Показано {pagedEquipment.length} из {filteredEquipment.length}</Text>
                <Pagination current={equipmentPage} pageSize={equipmentPageSize} total={filteredEquipment.length} onChange={(nextPage, nextPageSize) => { setEquipmentPage(nextPage); setEquipmentPageSize(nextPageSize); }} />
              </div>
            </Card>
          </Col>

          <Col xs={24} xl={8}>
            <Card variant="borderless" style={{ borderRadius: 24, boxShadow: "0 10px 28px rgba(15, 23, 42, 0.08)", border: "1px solid rgba(15, 23, 42, 0.06)", background: "linear-gradient(180deg, #ffffff 0%, #fbfdff 100%)", height: "100%" }} styles={{ body: { height: "100%", display: "flex", flexDirection: "column", gap: 14, padding: 20 } }}>
              <div><Title level={4} style={{ margin: 0 }}>Текущая программа</Title><Text style={{ color: colorTextSecondary }}>Подробности по выбранному оборудованию и онлайн-сигнатура в амперах.</Text></div>

              <div style={{ padding: 14, borderRadius: 16, border: `1px solid ${colorBorderSecondary}`, background: "linear-gradient(180deg, rgba(248,250,252,0.95), rgba(255,255,255,0.95))" }}>
                <Space direction="vertical" size={10} style={{ width: "100%" }}>
                  <div>
                    <Text type="secondary">Оборудование</Text>
                    <div style={{ fontWeight: 700, marginTop: 2 }}>{selectedEquipment?.name ?? "Не выбрано"}</div>
                    <Text type="secondary" style={{ fontSize: 12 }}>{(selectedEquipment?.shop ?? "") + (selectedEquipment?.sectionName ? ` • ${selectedEquipment.sectionName}` : "")}</Text>
                  </div>



                  <div><Text type="secondary">Программа</Text><div style={{ fontWeight: 700, marginTop: 2 }}>{signature?.activeProgram ?? "Нет данных"}</div></div>

                  <div>
                    <Text type="secondary">Уверенность: {Math.round((signature?.confidence ?? 0) * 100)}%</Text>
                    <Progress percent={Math.round((signature?.confidence ?? 0) * 100)} showInfo={false} strokeColor="#2563eb" trailColor="#e5e7eb" size={["100%", 8]} style={{ marginTop: 8 }} />
                  </div>

                  <Row gutter={[8, 8]}>
                    <Col span={12}><Text type="secondary" style={{ fontSize: 12 }}>Контроллер</Text><div>{selectedEquipment?.controllerId ?? "n/a"}</div></Col>
                    <Col span={12}><Text type="secondary" style={{ fontSize: 12 }}>IP</Text><div>{selectedEquipment?.controllerIp ?? "n/a"}</div></Col>
                  </Row>
                </Space>
              </div>

              <div style={{ flex: 1, minHeight: 220 }}><Text type="secondary" style={{ fontSize: 12 }}>Сырой токовый сигнал, A</Text><SignalChart data={signature?.points ?? []} height={220} /></div>
            </Card>
          </Col>
        </Row>
      </motion.div>

      <style>{`.monitoring-selected-row td { background: linear-gradient(90deg, rgba(37, 99, 235, 0.09), rgba(37, 99, 235, 0.03)) !important; }`}</style>
    </motion.div>
  );
};

export default MonitoringForm;

