import type { ControllerStatus, DeviceStatus } from "@/features/devices/api";

export const WORKSHOP_SECTION_SEPARATOR = ":::";
export const DEFAULT_EQUIPMENT_PAGE_SIZE = 4;

export const LOAD_REGISTER_ERROR_TEXT = "Не удалось загрузить реестр оборудования";
export const LOAD_MACHINE_TYPES_WARNING_TEXT = "Не удалось загрузить типы оборудования";
export const LOAD_WORKSHOPS_WARNING_TEXT = "Не удалось загрузить цехи и участки";
export const LOAD_WAITING_CONTROLLERS_WARNING_TEXT = "Не удалось загрузить ожидающие контроллеры";

export const equipmentStatusMeta: Record<DeviceStatus, { label: string; color: string }> = {
    online: { label: "В работе", color: "success" },
    warning: { label: "Нужна проверка", color: "warning" },
    offline: { label: "Нет сигнала", color: "default" },
};

export const controllerStatusMeta: Record<ControllerStatus, { label: string; color: string }> = {
    online: { label: "Подключён", color: "success" },
    waiting: { label: "Ожидает привязки", color: "processing" },
    offline: { label: "Не в сети", color: "default" },
};
