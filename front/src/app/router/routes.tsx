import { createBrowserRouter } from "react-router-dom";
import { LoginPage } from "@/pages/auth/LoginPage";
import { DashboardPage } from "@/pages/dashboard/DashboardPage";
import { NotFoundPage } from "@/pages/not-found/NotFoundPage";
import {RequireAdmin, RequireAuth, RequireGuest} from "./guards";
import { AppLayout } from "@/app/layout/AppLayout";
import DevicesPage from "@/pages/devices/DevicesPage.tsx";
import MonitoringPage from "@/pages/monitoring/MonitoringPage.tsx";
import AnalysisPage from "@/pages/analysis/AnalysisPage.tsx";
import LogPage from "@/pages/log/LogPage.tsx";
import UserPage from "@/pages/users/UserPage.tsx";
import NotAuthorizedPage from "@/pages/not-authorized/NotAuthorizedPage.tsx";
import PatternPage from "@/pages/pattern/PatternPage.tsx";
import AnalyticsPage from "@/pages/analytics/AnalyticsPage.tsx";

export const router = createBrowserRouter([
    {
        path: "/login",
        element: (
            <RequireGuest>
                <LoginPage />
            </RequireGuest>
        ),
    },
    {
        path: "/403",
        element: <NotAuthorizedPage />,
    },
    {
        path: "/",
        element: (
            <RequireAuth>
                <AppLayout />
            </RequireAuth>
        ),
        children: [
            {
                index: true,
                element: <DashboardPage />
            },
            {
                path: "/devices",
                element: (
                    <RequireAdmin>
                        <DevicesPage/>
                    </RequireAdmin>
                    )
            },
            {
                path: "/monitoring",
                element: <MonitoringPage/>
            },
            {
                path: "/analysis",
                element: <AnalysisPage/>
            },
            {
                path: "/log",
                element: <LogPage/>
            },
            {
                path: "/users",
                element: (
                    <RequireAdmin>
                        <UserPage />
                    </RequireAdmin>
                )
            },
            {
                path: "/pattern",
                element: (
                    <RequireAdmin>
                        <PatternPage />
                    </RequireAdmin>
                )
            },
            {
                path: "/analytics",
                element: <AnalyticsPage />
            },
            {
                path: "/enterprise-analytics",
                element: <AnalyticsPage />
            }
        ]
    },
    // всё неизвестное уходит в 404
    { path: "*", element: <NotFoundPage /> },
]);
