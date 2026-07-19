import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { http } from "@/shared/api/http";
import { eventLogQueryKeys } from "@/features/log/queryKeys";

export type EventLogItem = {
    eventId: string | null;
    eventTime: string | null;
    timeText: string | null;
    machineId: string | null;
    machineName: string | null;
    inventoryNumber: string | null;
    workshopName: string | null;
    nameSection: string | null;
    typeName: string | null;
    eventType: string | null;
    eventName: string | null;
    status: string | null;
    durationSec: number | null;
    durationText: string | null;
    comment: string | null;
    level: string | null;
    sourceType: string | null;
    sourceId: string | null;
};

export type EventLogQueryParams = {
    dateFrom: string;
    dateTo: string;
    eventType?: string | null;
    status?: string | null;
    level?: string | null;
    workshopId?: string | null;
    machineTypeId?: number | null;
    machineId?: string | null;
    search?: string | null;
    limit: number;
    offset: number;
};

export async function getEventLog(params: EventLogQueryParams): Promise<EventLogItem[]> {
    const { data } = await http.post<EventLogItem[]>("/api/event-log", params);

    return data;
}

export function useEventLog(params: EventLogQueryParams) {
    return useQuery({
        queryKey: eventLogQueryKeys.list(params),
        queryFn: () => getEventLog(params),
        staleTime: 30_000,
        placeholderData: keepPreviousData,
    });
}
