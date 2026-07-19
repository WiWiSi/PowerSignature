import {configureStore} from "@reduxjs/toolkit";
import { authReducer } from "@/features/auth/model";
import {themeReducer} from "@/features/theme/model/themeSlice.ts";

export const store = configureStore({
    reducer: {
        auth: authReducer,
        theme: themeReducer,
    }
});
export type RootState = ReturnType<typeof store.getState>;
export type AppDispatch = typeof store.dispatch;