import { http } from "@/shared/api/http"


export type EnterpriseAnalyticsRequest = {
    dateFrom: string;
    dateTo: string;
    workshopId: string | null;
    machineTypeId: number | null;
}

export type ReportFormat = "pdf" | "docx" | "xlsx" | "zip";

export type ReportType = "enterpriseAnalytics" | "eventLog" | "signatureAnalysis";

export type ReportExportRequest = {
    reportType: "enterpriseAnalytics";
    format: ReportFormat;
    dateFrom: string;
    dateTo: string;
    workshopId?: string | null;
    machineTypeId?: number | null;
}

export type AnalyticsSummary = {
    avgCycleSec: number;
    avgCycleText: string;
    totalIdleSec: number;
    totalIdleText: string;
    avgConfidencePercent: number;
    unknownCyclesPercent: number;
    avgUtilizationPercent: number;
    productionCyclesCount: number;
}

export type LoadChartItem = {
    id: string;
    name: string;
    utilizationPercent: number;
}

export type LoadDynamicsItem = {
    date: string;
    idlePercent: number;
    loadPercent: number;
    needCheckPercent: number;
    noConnectionPercent: number;
}

export type SummaryTableItem = {
    id: string;
    name: string;
    idleSec: number;
    workSec: number;
    reviewSec: number;
    offlineSec: number;
    cyclesCount: number;
    idleTimeText: string;
    workTimeText: string;
    machinesCount: number;
    unknownCycles: number;
    unknownPercent: number;
    offlineTimeText: string;
    confidencePercent: number;
    utilizationPercent: number;
}

export type TimeStructureItem = {
    name: string;
    percent: number;
    durationSec: number;
}

export type UnknownCycleItem = {
    machine: string;
    section: string;
    startAt: string;
    fileName: string;
    timeText: string;
    workshop: string;
    machineId: string;
    cycleRawUri: string;
    durationSec: number;
    durationText: string;
    confidencePercent: number;
    productionCycleId: string;
}

export type EnterpriseAnalyticsResponse = {
    mode: "enterprise" | "workshop";
    groupType: "workshop" | "section";
    summary: AnalyticsSummary;
    loadChart: LoadChartItem[];
    loadDynamics: LoadDynamicsItem[];
    summaryTable: SummaryTableItem[];
    timeStructure: TimeStructureItem[];
    unknownCycles: UnknownCycleItem[];
}
export type Workshop = {
    id: string;
    name: string;
}
export type MachineType = {
    id: number;
    type_name?: string;
    typeName?: string;
}

export async function fetchEnterpriseAnalytics(
    body: EnterpriseAnalyticsRequest
): Promise<EnterpriseAnalyticsResponse> {
    const { data } = await http.post<EnterpriseAnalyticsResponse>("/api/enterprise-analytics", body)
    return data
}

export async function getWorkshop(){
    const { data } = await http.get<Workshop[]>("/api/workshop");
    return data;
}
export async function getMachineType(){
    const { data } = await http.get<MachineType[]>("/api/machine-type");
    return data;
}

export async function exportReport(request: ReportExportRequest): Promise<Blob> {
    const response = await http.post("/api/reports/export", request, {
        responseType: "blob",
    });

    return response.data;
}
