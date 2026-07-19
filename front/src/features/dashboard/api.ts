import { useQuery } from "@tanstack/react-query";
import { http } from "@/shared/api/http.ts";
import { dashboardQueryKeys } from "@/features/dashboard/queryKeys.ts";

export type InfoDashboards = {
    countMachines: number;
    countConnect: number;
    unknownCycles: number;
    warning: number;
    statusDistribution: StatusItem[];
};

export type StatusItem = {
    name: string;
    count: number;
};

export type ProblemEquipmentItem = {
    machineId: string;
    machineName: string;
    inventoryNumber: string;
    typeName: string;
    workshopName: string;
    sectionName: string;
    bindingId: string | null;
    microcontrollerId: string | null;
    microName: string | null;
    microIp: string | null;
    statusName: string;
    problemType: string;
    problemReason: string;
    statusStartedAt: string | null;
    lastActivityAt: string | null;
    durationSec: number | null;
    durationText: string | null;
    confidence: number | null;
    unknownCyclesCount: number;
    priority: number;
};

export async function getInfoDashboards() {
    const { data } = await http.get<InfoDashboards[]>("/api/info-dashboards");
    return data;
}

export async function getProblemEquipment(): Promise<ProblemEquipmentItem[]> {
    const response = await http.get<ProblemEquipmentItem[]>("/api/problem-equipment");
    return response.data;
}

export function useProblemEquipment() {
    return useQuery({
        queryKey: dashboardQueryKeys.problemEquipment(),
        queryFn: getProblemEquipment,
        staleTime: 30_000,
        refetchInterval: 60_000,
    });
}
