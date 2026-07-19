import { ConfigProvider, theme } from "antd";
import type { ReactNode } from "react";
import { useAppSelector } from "@/app/store/hooks";

export function AntdProvider({ children }: { children: ReactNode }) {
    const mode = useAppSelector((state) => state.theme.mode);
    const isDark = mode === "dark";

    return (
        <ConfigProvider
            theme={{
                algorithm: isDark ? theme.darkAlgorithm : theme.defaultAlgorithm,
                token: {
                    borderRadius: 12,
                    controlHeight: 40,
                    controlHeightLG: 48,
                    colorPrimary: "#3b82f6",
                    colorInfo: "#3b82f6",
                    colorSuccess: isDark ? "#22c55e" : "#16a34a",
                    colorWarning: isDark ? "#f59e0b" : "#d97706",
                    colorError: isDark ? "#ef4444" : "#dc2626",
                },
                components: {
                    Button: {
                        borderRadiusLG: 16,
                    },
                    Input: {
                        borderRadiusLG: 16,
                    },
                    Card: {
                        borderRadiusLG: 20,
                    },
                    Table: {
                        borderColor: isDark ? "#2b3242" : "#e5e7eb",
                    },
                    Menu: {
                        itemHeight: 46,
                        itemBorderRadius: 14,
                        activeBarHeight: 0,
                    },
                    Layout: {
                        headerBg: "transparent",
                        siderBg: "transparent",
                    },
                    Dropdown: {
                        paddingBlock: 8,
                    },
                },
            }}
        >
            {children}
        </ConfigProvider>
    );
}
