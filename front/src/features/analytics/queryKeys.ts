export const analyticsQueryKeys = {
    all: ["analytics"] as const,
    enterprise: (filters: {
        dateFrom: string;
        dateTo: string;
        workshopId: string | null;
        machineTypeId: number | null;
    }) => [...analyticsQueryKeys.all, "enterprise", filters] as const,
    workshops: () => [...analyticsQueryKeys.all, "workshops"] as const,
    machineTypes: () => [...analyticsQueryKeys.all, "machine-types"] as const,
};
