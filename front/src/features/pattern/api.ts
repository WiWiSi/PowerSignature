import {http} from "@/shared/api/http.ts";

export type PatternRegisterDto = {
    id: string;
    partId: string ;
    detailName: string;
    code: string;
    machineId: string;
    machineName: string;
    workshopName: string;
    rawUri: string;
    file: string;
    createByUserId: string;
    createUser: string;
    data: string;
    status: string;
};

export async function getPatternRegister() {
    const { data } = await http.get<PatternRegisterDto[]>("/api/pattern-registers");
    return data;
}

export type PatternChartPointDto = {
    x: number;
    y: number;
    windowIndex?: number | null;
    envelopePeak?: number | null;
    envelopeP95?: number | null;
    envelopeMax?: number | null;
    envelopeMean?: number | null;
    currentRms?: number | null;
};

export type PatternChartResponseDto = {
    points: PatternChartPointDto[];
    values: number[];
    currentValues: number[];
    envelopeValues: number[];
    rawCurrentPoints: PatternChartPointDto[];
    envelopePoints: PatternChartPointDto[];
    rmsTrendPoints: PatternChartPointDto[];
    envelopeMeanTrendPoints: PatternChartPointDto[];
    peakEnvelopeTrendPoints: PatternChartPointDto[];
};

export async function getPatternChart(rawUri: string) {
    const { data } = await http.post<PatternChartResponseDto>("/api/pattern-chart", {
        RawUri: rawUri,
    });
    return data;
}

export type SetPatternActiveDto = {
    patternId: string;
    isActive: boolean;
};

export async function setPatternActive({ patternId, isActive }: SetPatternActiveDto) {
    await http.patch(`/api/patterns/${patternId}/active`, {
        isActive,
    });

    return {
        patternId,
        isActive,
    };
}
