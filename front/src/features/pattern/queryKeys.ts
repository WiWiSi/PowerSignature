export const patternQueryKeys = {
    all: ["pattern"] as const,
    register: () => [...patternQueryKeys.all, "register"] as const,
};
