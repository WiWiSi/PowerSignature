import { http } from "@/shared/api/http";

export type DeviceStatus = "online" | "warning" | "offline";
export type ControllerStatus = "online" | "waiting" | "offline";

export type EquipmentRegisterDto = {
    bindingId: string | null;
    bindingIp?: string | null;
    statusName: string | null;
    workshopName: string;
    nameSection?: string | null;
    machineId: string;
    machineName: string;
    inventoryNumber?: string | null;
    typeName: string;
    machineTypeId?: number | null;
    microId: string | null;
    microName: string | null;
    microIp: string | null;
    endAt: string | null;
};

export type WaitingControllerDto = {
    id: string;
    microName: string | null;
    microIp: string | null;
    bindingIp?: string | null;
    startConnect: string | null;
};

export type WaitingMachineDto = {
    id: string;
    name: string;
    workshopSection: string;
    inventoryNumber: string;
};

export type ControllerItem = {
    id: string;
    name: string;
    ip: string;
    lastSignalAt: string | null;
    status: ControllerStatus;
    firmware: string;
    attachedEquipmentId?: string;
};

export type EquipmentItem = {
    id: string;
    bindingId?: string | null;
    shop: string;
    name: string;
    type: string;
    inventoryNumber?: string;
    machineTypeId?: number | null;
    workshopName?: string;
    sectionName?: string | null;
    status: DeviceStatus;
    lastSignalAt: string | null;
    controllerId?: string;
};

export type MachineType = {
    id: number;
    type_name?: string;
    typeName?: string;
};

export type ListWorkshopSection = {
    workshop: string;
    sections: (string | null)[] | null;
};

export type CreateEquipmentPayload = {
    machineName: string;
    inventoryNumber: string;
    machineTypeId: number | null;
    machineTypeName: string;
    workshopName: string;
    sectionName: string | null;
};

export type CreateMachineTypePayload = { TypeName: string };
export type CreateMachineTypeResponse = { success: boolean; message: string };

export type AddMachinePayload = {
    PName: string;
    PInventoryName: string;
    PTypeName: string;
    PWorkshopName: string;
    PSectionName: string | null;
};

export type AddMachineResponse = {
    success: boolean;
    message?: string;
};

export type UpdateMachinePayload = {
    workshopName: string;
    sectionName: string | null;
    inventoryNumber: string;
    name: string;
    type: number;
};

export type UpdateMachineResponse = {
    success: boolean;
    message?: string;
};

export type AddBindingPayload = {
    PMachineId: string;
    PMicrocontrollerId: string;
};

export type AddBindingResponse = {
    success: boolean;
    message?: string;
};

export type ChangeBindingPayload = {
    PId: string;
    PMachineId: string;
    PMicrocontrollerId: string;
};

export type ChangeBindingResponse = {
    success: boolean;
    message?: string;
};

export type EndBindingResponse = {
    success: boolean;
    message?: string;
};

export async function getEquipmentRegister() {
    const { data } = await http.get<EquipmentRegisterDto[]>("/api/equipment-register");
    return data;
}

export async function getWaitingControllers() {
    const { data } = await http.get<WaitingControllerDto[]>("/api/waiting-controller");
    return data;
}

export async function getMachineType() {
    const { data } = await http.get<MachineType[]>("/api/machine-type");
    return data;
}

export async function getListWorkshopSection() {
    const { data } = await http.get<ListWorkshopSection[]>("/api/list-workshop-section");
    return data;
}

export async function createMachineType(payload: CreateMachineTypePayload) {
    const { data } = await http.post<CreateMachineTypeResponse>("/api/add-machine-types", payload);
    return data;
}

export async function getWaitingMachine() {
    const { data } = await http.get<WaitingMachineDto[]>("/api/waiting-machine");
    return data;
}

export async function addMachine(payload: AddMachinePayload) {
    const { data } = await http.post<AddMachineResponse>("/api/add-machines", payload);
    return data;
}

export async function updateMachine(machineId: string, payload: UpdateMachinePayload) {
    const { data } = await http.put<UpdateMachineResponse>(`/api/machines/${machineId}`, payload);
    return data;
}

export async function addBinding(payload: AddBindingPayload) {
    const { data } = await http.post<AddBindingResponse>("/api/add-bindings", payload);
    return data;
}

export async function changeBinding(payload: ChangeBindingPayload) {
    const { data } = await http.post<ChangeBindingResponse>("/api/change-bindings", payload);
    return data;
}

export async function endBinding(bindingId: string) {
    const { data } = await http.patch<EndBindingResponse>(`/api/bindings/${bindingId}/end-at`);
    return data;
}

const mapStatus = (statusName: string | null): DeviceStatus => {
    if (!statusName || statusName === "Нет сигнала") return "offline";
    if (statusName === "В работе") return "online";
    return "warning";
};

export function mapEquipmentRegister(rows: EquipmentRegisterDto[]) {
    const equipment: EquipmentItem[] = rows.map((r) => ({
        id: r.machineId,
        bindingId: r.bindingId,
        shop: r.workshopName,
        workshopName: r.workshopName,
        sectionName: r.nameSection?.trim() ? r.nameSection.trim() : null,
        name: r.machineName,
        type: r.typeName,
        inventoryNumber: r.inventoryNumber ?? undefined,
        machineTypeId: r.machineTypeId ?? null,
        status: mapStatus(r.statusName),
        lastSignalAt: r.endAt ?? null,
        controllerId: r.microId ?? undefined,
    }));

    const controllersMap = new Map<string, ControllerItem>();

    for (const r of rows) {
        if (!r.microId) continue;
        if (controllersMap.has(r.microId)) continue;

        controllersMap.set(r.microId, {
            id: r.microId,
            name: r.microName ?? "Без названия",
            ip: r.bindingIp ?? r.microIp ?? "-",
            firmware: "n/a",
            lastSignalAt: r.endAt ?? null,
            status: r.statusName ? "online" : "offline",
            attachedEquipmentId: r.machineId,
        });
    }

    return { equipment, controllers: Array.from(controllersMap.values()) };
}

export function mapWaitingControllers(rows: WaitingControllerDto[]): ControllerItem[] {
    return rows.map((r) => ({
        id: r.id,
        name: r.microName ?? "n/a",
        ip: r.bindingIp ?? r.microIp ?? "-",
        firmware: "n/a",
        lastSignalAt: r.startConnect ?? null,
        status: "waiting",
    }));
}

export const parseBackendTs = (value?: string | null): Date | null => {
    if (!value) return null;

    const normalized = value
        .replace(/(\.\d{3})\d+/, "$1")
        .replace("+00:00", "Z");

    const d = new Date(normalized);
    return Number.isNaN(d.getTime()) ? null : d;
};
