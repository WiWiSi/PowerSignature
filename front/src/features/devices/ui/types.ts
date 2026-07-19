import type { CreateEquipmentPayload } from "@/features/devices/api";

export type EquipmentFormValues = {
    name: string;
    inventoryNumber: string;
    typeId: string;
    workshopSection: string;
};

export type ControllerFormValues = {
    name: string;
    ip: string;
    firmware: string;
};

export type BindingFormValues = {
    equipmentId: string;
    controllerId: string;
};

export type EquipmentTypeOption = {
    label: string;
    value: string;
    typeName: string;
    machineTypeId: number | null;
};

export type WorkshopTreeNode = {
    title: string;
    value: string;
    key: string;
    selectable?: boolean;
    disabled?: boolean;
    children?: WorkshopTreeNode[];
};

export type WorkshopSelection = {
    workshopName: string;
    sectionName: string | null;
};

export type EquipmentCreateFormPayload = CreateEquipmentPayload & {
    typeId: string;
    workshopSection: string;
};

export type EquipmentColumnFilters = {
    status: string[];
    shop: string[];
    type: string[];
    controllerBinding: string[];
};
