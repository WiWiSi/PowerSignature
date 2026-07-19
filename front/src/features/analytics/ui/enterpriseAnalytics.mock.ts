export type PeriodFilter = "24h" | "custom";

export const PERIOD_OPTIONS: { value: PeriodFilter; label: string }[] = [
    { value: "24h", label: "Последние 24 часа" },
    { value: "custom", label: "Произвольный период" },
];
