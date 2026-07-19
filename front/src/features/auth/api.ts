import axios from "axios";
import { http } from "@/shared/api/http";
import { env } from "@/shared/config/env";


export type LoginDto = { login: string; password: string };
export type LoginResponse = {
    userId: string;
    lastName: string;
    firstName: string;
    surname: string | null;
    roleName: string;
    roleCode: string;
    accessToken: string;
};
export type RefreshResponse = { accessToken: string; };

const refreshHttp = axios.create({
    baseURL: env.API_URL,
    withCredentials: true,
});


export async function login(dto: LoginDto) {
    const { data } = await http.post<LoginResponse>("/auth/login", dto);
    return data;
}
export async function refresh() {
    const { data } = await refreshHttp.post<RefreshResponse>("/auth/refresh");
    return data;
}
