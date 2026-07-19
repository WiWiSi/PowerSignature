import { createSlice, type PayloadAction } from "@reduxjs/toolkit";
import {
    clearAccessToken,
    clearSessionData,
    getAccessToken,
    getSessionData,
    moveSessionDataToTokenStorage,
    setAccessToken,
    setSessionData,
} from "@/shared/lib/storage";

type AuthState = {
    userId: string | null;
    lastName: string | null;
    firstName: string | null;
    surname: string | null;
    roleName: string | null;
    roleCode: string | null;
    accessToken: string | null;
};

const savedSession = getSessionData();

const initialState: AuthState = {
    userId: savedSession?.userId ?? null,
    lastName: savedSession?.lastName ?? null,
    firstName: savedSession?.firstName ?? null,
    surname: savedSession?.surname ?? null,
    roleName: savedSession?.roleName ?? null,
    roleCode: savedSession?.roleCode ?? null,
    accessToken: getAccessToken(),
};

const slice = createSlice({
    name: "auth",
    initialState,
    reducers: {
        setSession(
            state,
            action: PayloadAction<{ userId: string; lastName: string; firstName: string; surname: string; roleName: string; roleCode: string; accessToken: string; remember?: boolean }>
        ) {
            state.userId = action.payload.userId;
            state.lastName = action.payload.lastName;
            state.firstName = action.payload.firstName;
            state.surname = action.payload.surname;
            state.roleName = action.payload.roleName;
            state.roleCode = action.payload.roleCode;
            state.accessToken = action.payload.accessToken;
            setAccessToken(action.payload.accessToken, action.payload.remember ?? true);
            setSessionData(
                {
                    userId: action.payload.userId,
                    lastName: action.payload.lastName,
                    firstName: action.payload.firstName,
                    surname: action.payload.surname,
                    roleName: action.payload.roleName,
                    roleCode: action.payload.roleCode,
                },
                action.payload.remember ?? true
            );
        },
        setAccessTokenOnly(state, action: PayloadAction<string | { accessToken: string; remember?: boolean }>) {
            const accessToken = typeof action.payload === "string" ? action.payload : action.payload.accessToken;
            const remember = typeof action.payload === "string" ? true : (action.payload.remember ?? true);

            state.accessToken = accessToken;
            setAccessToken(accessToken, remember);
            moveSessionDataToTokenStorage();
        },
        logout(state) {
            state.userId = null;
            state.lastName = null;
            state.firstName = null;
            state.surname = null;
            state.roleName = null;
            state.roleCode = null;
            state.accessToken = null;
            clearAccessToken();
            clearSessionData();
        },
    },
});

export const { setSession, setAccessTokenOnly, logout } = slice.actions;
export const authReducer = slice.reducer;
