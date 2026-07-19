export const dashboardQueryKeys = {
    all: ["dashboards"] as const,
    info: () => [...dashboardQueryKeys.all, "info"] as const,
    problemEquipment: () => [...dashboardQueryKeys.all, "problem-equipment"] as const,
};
