export const devicesQueryKeys = {
    all: ["devices"] as const,
    register: () => [...devicesQueryKeys.all, "register"] as const,
    machineTypes: () => [...devicesQueryKeys.all, "machine-types"] as const,
    waitingMachines: () => [...devicesQueryKeys.all, "waiting-machines"] as const,
    waitingController: () => [...devicesQueryKeys.all, "waiting-controller"] as const,
};
