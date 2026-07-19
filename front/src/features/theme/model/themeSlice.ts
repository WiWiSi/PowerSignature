import { createSlice, type PayloadAction } from "@reduxjs/toolkit";

export type ThemeMode = "light" | "dark";

const STORAGE_KEY = "app-theme";

function getInitialTheme(): ThemeMode {
    if (typeof window === "undefined") return "light";

    const savedTheme = localStorage.getItem(STORAGE_KEY);
    return savedTheme === "dark" ? "dark" : "light";
}

type ThemeState = {
    mode: ThemeMode;
};

const initialState: ThemeState = {
    mode: getInitialTheme(),
};

const themeSlice = createSlice({
    name: "theme",
    initialState,
    reducers: {
        setTheme(state, action: PayloadAction<ThemeMode>) {
            state.mode = action.payload;
            if (typeof window !== "undefined") {
                localStorage.setItem(STORAGE_KEY, action.payload);
            }
        },
        toggleTheme(state) {
            state.mode = state.mode === "dark" ? "light" : "dark";
            if (typeof window !== "undefined") {
                localStorage.setItem(STORAGE_KEY, state.mode);
            }
        },
    },
});

export const { setTheme, toggleTheme } = themeSlice.actions;
export const themeReducer = themeSlice.reducer;