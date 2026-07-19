import {http} from "@/shared/api/http.ts";
import {env} from "@/shared/config/env.ts";
import { getAccessToken } from "@/shared/lib/storage";

export type MonitoringStatus = "online" | "warning" | "offline" | "needs_check";

export type MonitoringTableItem = {
    id: string;
    uid: string | null;
    name: string;
    status: MonitoringStatus;
    type: string;
    current: number;
    lastSignalAt: string | null;
    shop: string;
    sectionName: string | null;
    controllerId: string;
    controllerIp: string;
    activeProgram: string;
};

export type SignalPoint = {
    sample: number;
    amp: number;
};

export type CurrentSignature = {
    equipmentId: string;
    activeProgram: string;
    confidence: number;
    sampledAt: string;
    points: SignalPoint[];
};

export type SignatureSampleMessage = {
    equipmentId: string;
    activeProgram: string;
    confidence: number;
    unit?: string;
    sample: number;
    amp: number;
    cycleId: number;
    sampledAt: string;
};

export type MonitoringStatusMessage = {
    type: "status";
    equipmentId: string;
    statusName: string | null;
    changedAt: string;
};

export type MonitoringRegisterDto = {
    id: string;
    machineName: string;
    workshopName: string;
    nameSection: string | null;
    statusName: string | null;
    typeName: string;
    endAt: string | null;
    microName: string;
    microIp: string;
    uid: string | null;
};

export const mapMonitoringStatusName = (statusName: string | null): MonitoringStatus => {
    const normalizedStatus = statusName?.trim();

    if (!normalizedStatus) return "needs_check";
    if (normalizedStatus === "В работе") return "online";
    if (normalizedStatus === "Простой") return "warning";
    if (normalizedStatus === "Нет связи" || normalizedStatus === "Нет сигнала") return "offline";

    return "needs_check";
};

export async function getMonitoringRegister() {
    const { data } = await http.get<MonitoringRegisterDto[]>("/api/monitoring-register");
    return data;
}

export function mapMonitoringRegister(rows: MonitoringRegisterDto[]): MonitoringTableItem[] {
    return rows.map((r) => ({
        id: r.id,
        uid: r.uid,
        name: r.machineName,
        status: mapMonitoringStatusName(r.statusName),
        type: r.typeName,
        current: 0,
        lastSignalAt: r.endAt ?? null,
        shop: r.workshopName,
        sectionName: r.nameSection?.trim() ? r.nameSection.trim() : null,
        controllerId: r.microName ?? "n/a",
        controllerIp: r.microIp ?? "n/a",
        activeProgram: "n/a",
    }));
}

function resolveApiUrl(): URL {
    const baseOrigin =
        typeof window === "undefined"
            ? "http://localhost"
            : window.location.origin;

    return new URL(env.API_URL, `${baseOrigin}/`);
}

export function createSignatureSocket(equipmentId: string): WebSocket {
    const url = resolveApiUrl();
    url.protocol = url.protocol === "https:" ? "wss:" : "ws:";
    url.pathname = "/ws/monitoring-signature";
    url.searchParams.set("equipmentId", equipmentId);

    const token = getAccessToken();
    if (token) {
        url.searchParams.set("access_token", token);
    }

    return new WebSocket(url.toString());
}
