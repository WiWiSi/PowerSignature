import {QueryClient} from "@tanstack/react-query";

export const queryClient = new QueryClient({
    defaultOptions: {
        queries:{
            staleTime: 1000 * 60 * 2, // 2 минуты данные свежие
            gcTime: 1000 * 60 * 5, // неиспользуемый кэш живет 5 минут
            refetchOnWindowFocus: false,
        }
    }
});