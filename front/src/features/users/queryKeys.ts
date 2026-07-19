export const usersQueryKeys = {
    all: ["users"] as const,
    register: () => [...usersQueryKeys.all, "register"] as const,
    roles: () => [...usersQueryKeys.all, "roles"] as const,
    workshopSections: () => [...usersQueryKeys.all, "workshop-sections"] as const,
};
