export const analysisQueryKeys = {
    all: ["analysis"] as const,
    allInfo: () => [...analysisQueryKeys.all, "pattern-all-info"] as const,
    compareChart: (productionCycleId: string | null) =>
        [...analysisQueryKeys.all, "pattern-compare-chart", productionCycleId] as const,
};
