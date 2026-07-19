import { parseBackendTs } from "@/features/devices/api";
import type { PatternAllInfoItem } from "@/features/analysis/api";

export function formatDuration(seconds: number | null | undefined): string {
    if (seconds === null || seconds === undefined || !Number.isFinite(seconds)) return "—";

    const totalSeconds = Math.max(0, Math.floor(seconds));
    if (totalSeconds < 60) {
        return `${totalSeconds} сек`;
    }

    if (totalSeconds < 3600) {
        const minutes = Math.floor(totalSeconds / 60);
        const remainderSeconds = totalSeconds % 60;
        return remainderSeconds > 0 ? `${minutes} мин ${remainderSeconds} сек` : `${minutes} мин`;
    }

    const hours = Math.floor(totalSeconds / 3600);
    const minutes = Math.floor((totalSeconds % 3600) / 60);
    return `${hours} ч ${String(minutes).padStart(2, "0")} мин`;
}

export function formatDateTime(value: string | null | undefined): string {
    const date = parseBackendTs(value);
    if (!date) return "Не указано";

    return new Intl.DateTimeFormat("ru-RU", {
        day: "2-digit",
        month: "2-digit",
        year: "numeric",
        hour: "2-digit",
        minute: "2-digit",
    }).format(date);
}

export function formatDate(value: string | null | undefined): string {
    const date = parseBackendTs(value);
    if (!date) return "Не указано";

    return new Intl.DateTimeFormat("ru-RU", {
        day: "2-digit",
        month: "2-digit",
        year: "numeric",
    }).format(date);
}

export function formatTime(value: string | null | undefined): string {
    const date = parseBackendTs(value);
    if (!date) return "Не указано";

    return new Intl.DateTimeFormat("ru-RU", {
        hour: "2-digit",
        minute: "2-digit",
    }).format(date);
}

export function getShortId(id: string | null | undefined): string {
    return id?.slice(0, 8) ?? "—";
}

export function getPatternTitle(item: PatternAllInfoItem): string {
    const rawUri = item.patternRawUri?.trim();
    if (rawUri) {
        const normalized = rawUri.replace(/\\/g, "/");
        const fileName = normalized.split("/").filter(Boolean).pop();
        if (fileName) return fileName;
    }

    if (item.patternId) {
        return `REF-${getShortId(item.patternId)}`;
    }

    return "Нет эталона";
}

export function formatDetailLabel(value: string | null | undefined): string {
    if (!value?.trim()) return "деталь не указана";

    return value
        .trim()
        .replace(/^detail(?=[\s_-]|$)/i, "деталь")
        .replace(/[_-]+/g, " ")
        .replace(/\s+/g, " ")
        .trim();
}
