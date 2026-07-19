import { Provider as ReduxProvider } from "react-redux";
import { store } from "@/app/store/store";
import { AntdProvider } from "@/app/providers/AntdProvider";
import { RouterProvider } from "@/app/providers/RouterProvider";
import {QueryClientProvider} from "@tanstack/react-query";
import {queryClient} from "@/shared/api/query.ts";

export function App() {
    return (
        <ReduxProvider store={store}>
            <QueryClientProvider client={queryClient}>
                <AntdProvider>
                    <RouterProvider />
                </AntdProvider>
            </QueryClientProvider>
        </ReduxProvider>
    );
    // Provider — это обёртка, которая даёт “глобальные возможности” всем дочерним компонентам.
    // Чтобы любой компонент внутри дерева мог:
    //     читать Redux state
    //     использовать роутер
    //     рендериться с общей темой AntD
}