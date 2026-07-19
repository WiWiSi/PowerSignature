import type { EventLogQueryParams } from "@/features/log/api";

export const eventLogQueryKeys = {
    all: ["event-log"] as const,
    list: (params: EventLogQueryParams) => [...eventLogQueryKeys.all, params] as const,
};
