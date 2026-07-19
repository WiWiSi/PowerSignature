import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { http } from "@/shared/api/http";
import { analysisQueryKeys } from "@/features/analysis/queryKeys";

export type PatternAllInfoItem = {
    productionCycleId: string;
    startAt: string;
    endAt: string;
    durationSec: number;
    machineDeviceId: string;
    machineId: string;
    machineName: string | null;
    workshopName: string | null;
    nameSection: string | null;
    patternId: string | null;
    patternRawUri: string | null;
    cycleRawUri: string | null;
    similarity: number | null;
    partId: string | null;
    partName: string | null;
    partCode: string | null;
};

export type PatternChartPoint = {
    x: number;
    y: number;
    windowIndex?: number | null;
    envelopePeak?: number | null;
    envelopeP95?: number | null;
    envelopeMax?: number | null;
    envelopeMean?: number | null;
    currentRms?: number | null;
};

export type SignatureProcessingMetadata = {
    inputUnit: string;
    unit: string;
    virtualGround: number;
    ctRatio: number;
    burdenOhm: number;
    adcReferenceV: number;
    adcResolutionBits: number;
    preprocessingVersion: string;
    currentUnit: string;
};

export type SignatureCurrentFeatures = {
    currentRms: number;
    envelopeMean: number;
    envelopePeak: number;
    envelopeMax: number;
    envelopeP95: number;
};

export type PatternCompareChartResponse = {
    patternPoints: PatternChartPoint[];
    cyclePoints: PatternChartPoint[];
    patternValues: number[];
    cycleValues: number[];
    patternCurrentValues: number[];
    cycleCurrentValues: number[];
    patternEnvelopeValues: number[];
    cycleEnvelopeValues: number[];
    patternRawCurrentPoints: PatternChartPoint[];
    cycleRawCurrentPoints: PatternChartPoint[];
    patternRmsTrendPoints: PatternChartPoint[];
    cycleRmsTrendPoints: PatternChartPoint[];
    patternEnvelopeMeanTrendPoints: PatternChartPoint[];
    cycleEnvelopeMeanTrendPoints: PatternChartPoint[];
    patternPeakEnvelopeTrendPoints: PatternChartPoint[];
    cyclePeakEnvelopeTrendPoints: PatternChartPoint[];
    patternProcessing: SignatureProcessingMetadata;
    cycleProcessing: SignatureProcessingMetadata;
    patternFeatures: SignatureCurrentFeatures;
    cycleFeatures: SignatureCurrentFeatures;
};

export type CreatePatternRequest = {
    partName: string;
    partCode: string;
    partDescription?: string;
    machineId?: string;
    productionCycleId: string;
    deactivatePrevious?: boolean;
};

export type CreatePatternResponse = {
    partId: string;
    patternId: string;
    rawUri: string;
};

export async function getPatternAllInfo(): Promise<PatternAllInfoItem[]> {
    const { data } = await http.get<PatternAllInfoItem[]>("/api/pattern-all-info");
    return data;
}

export async function getPatternCompareChart(productionCycleId: string): Promise<PatternCompareChartResponse> {
    const { data } = await http.post<PatternCompareChartResponse>("/api/pattern-compare-chart", {
        production_cycle_id: productionCycleId,
    });
    return data;
}

export async function createPattern(request: CreatePatternRequest): Promise<CreatePatternResponse> {
    const payload = {
        partName: request.partName,
        partCode: request.partCode,
        partDescription: request.partDescription?.trim() || undefined,
        machineId: request.machineId || undefined,
        productionCycleId: request.productionCycleId,
        deactivatePrevious: request.deactivatePrevious ?? true,
    };

    const { data } = await http.post<CreatePatternResponse>("/api/patterns", payload);
    return data;
}

export function usePatternAllInfo() {
    return useQuery({
        queryKey: analysisQueryKeys.allInfo(),
        queryFn: getPatternAllInfo,
        staleTime: 30_000,
    });
}

export function usePatternCompareChart(selectedProductionCycleId: string | null) {
    return useQuery({
        queryKey: analysisQueryKeys.compareChart(selectedProductionCycleId),
        queryFn: () => getPatternCompareChart(selectedProductionCycleId as string),
        enabled: Boolean(selectedProductionCycleId),
        staleTime: 30_000,
        placeholderData: keepPreviousData,
    });
}
