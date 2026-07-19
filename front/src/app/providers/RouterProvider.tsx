import { RouterProvider as RRDProvider } from "react-router-dom";
import { router } from "@/app/router/routes";

export function RouterProvider() {
    return <RRDProvider router={router} />;
}