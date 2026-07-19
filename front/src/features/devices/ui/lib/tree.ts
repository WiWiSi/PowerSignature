import type { EquipmentItem, ListWorkshopSection } from "@/features/devices/api";
import { WORKSHOP_SECTION_SEPARATOR } from "@/features/devices/ui/lib/constants";
import type { WorkshopSelection, WorkshopTreeNode } from "@/features/devices/ui/types";

const normalizeSections = (sections: (string | null)[] | null): string[] =>
    (sections ?? [])
        .filter((section): section is string => Boolean(section?.trim()))
        .map((section) => section.trim());

const parseWorkshopAndSectionFromShop = (shop?: string) => {
    const value = shop?.trim() ?? "";
    if (!value) return { workshop: "", section: null as string | null };

    const separators = [" - ", ` \u2022 `, " • ", ` \u2014 `, ` \u2013 `];
    for (const separator of separators) {
        const separatorIndex = value.indexOf(separator);
        if (separatorIndex <= 0) continue;

        const workshop = value.slice(0, separatorIndex).trim();
        const sectionRaw = value.slice(separatorIndex + separator.length).trim();
        return {
            workshop,
            section: sectionRaw.length > 0 ? sectionRaw : null,
        };
    }

    return { workshop: value, section: null as string | null };
};

export const mapWorkshopTreeData = (items: ListWorkshopSection[]): WorkshopTreeNode[] =>
    items
        .map(({ workshop, sections }) => {
            const normalized = normalizeSections(sections);

            return {
                title: workshop,
                value: `workshop:${workshop}`,
                key: `workshop:${workshop}`,
                selectable: false,
                disabled: normalized.length === 0,
                children: normalized.map((section) => ({
                    title: section,
                    value: `${workshop}${WORKSHOP_SECTION_SEPARATOR}${section}`,
                    key: `${workshop}:${section}`,
                })),
            };
        })
        .sort((a, b) => a.title.localeCompare(b.title, "ru"));

export const buildWorkshopFallbackTree = (items: EquipmentItem[]): WorkshopTreeNode[] => {
    const sectionsByWorkshop = new Map<string, Set<string>>();

    for (const item of items) {
        const parsedShop = parseWorkshopAndSectionFromShop(item.shop);
        const workshop = item.workshopName?.trim() || parsedShop.workshop;
        if (!workshop) continue;

        const section = item.sectionName?.trim() || parsedShop.section || "";
        if (!sectionsByWorkshop.has(workshop)) {
            sectionsByWorkshop.set(workshop, new Set<string>());
        }

        if (section) {
            sectionsByWorkshop.get(workshop)?.add(section);
        }
    }

    return Array.from(sectionsByWorkshop.entries())
        .sort(([a], [b]) => a.localeCompare(b, "ru"))
        .map(([workshop, sectionSet]) => {
            const sortedSections = Array.from(sectionSet.values()).sort((a, b) => a.localeCompare(b, "ru"));

            return {
                title: workshop,
                value: `fallback:workshop:${workshop}`,
                key: `fallback:workshop:${workshop}`,
                selectable: false,
                disabled: sortedSections.length === 0,
                children: sortedSections.map((section) => ({
                    title: section,
                    value: `${workshop}${WORKSHOP_SECTION_SEPARATOR}${section}`,
                    key: `fallback:${workshop}:${section}`,
                })),
            };
        });
};

export const parseWorkshopSelection = (value: string): WorkshopSelection => {
    const [workshopNameRaw, sectionNameRaw] = value.split(WORKSHOP_SECTION_SEPARATOR);
    const workshopName = workshopNameRaw?.trim() ?? "";
    const sectionName = sectionNameRaw?.trim() ? sectionNameRaw.trim() : null;

    return { workshopName, sectionName };
};