import type { EquipmentItem, MachineType } from "@/features/devices/api";
import { parseBackendTs } from "@/features/devices/api";
import type { EquipmentTypeOption } from "@/features/devices/ui/types";

export const mapMachineTypeOptions = (items: MachineType[]): EquipmentTypeOption[] =>
    items
        .map((item) => {
            const typeName = item.type_name ?? item.typeName ?? "";
            return {
                label: typeName,
                value: String(item.id),
                typeName,
                machineTypeId: item.id,
            };
        })
        .filter((item) => item.label.length > 0)
        .sort((a, b) => a.label.localeCompare(b.label, "ru"));

export const buildMachineTypeFallbackOptions = (items: EquipmentItem[]): EquipmentTypeOption[] =>
    Array.from(new Set(items.map((item) => item.type).filter(Boolean)))
        .sort((a, b) => a.localeCompare(b, "ru"))
        .map((typeName) => ({
            label: `${typeName} (fallback)`,
            value: `fallback:${typeName}`,
            typeName,
            machineTypeId: null,
        }));

export const formatDateTime = (value?: string | null) => {
    const d = parseBackendTs(value);
    if (!d) return "Неизвестно";

    return new Intl.DateTimeFormat("ru-RU", {
        day: "2-digit",
        month: "2-digit",
        year: "numeric",
        hour: "2-digit",
        minute: "2-digit",
    }).format(d);
};

export const hasKnownDateTime = (value?: string | null) => {
    const d = parseBackendTs(value);
    if (!d) return false;
    return d.getTime() > 0;
};

export const toStringArray = (value: unknown): string[] =>
    Array.isArray(value) ? value.map((item) => String(item)) : [];
