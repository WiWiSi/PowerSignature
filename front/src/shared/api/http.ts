import axios, { type AxiosError, type InternalAxiosRequestConfig } from "axios";
import { env } from "@/shared/config/env";
import { clearAccessToken, getAccessToken, setAccessToken } from "@/shared/lib/storage";

type RetriableRequestConfig = InternalAxiosRequestConfig & {
    _retry?: boolean;
};

export const http = axios.create({
    baseURL: env.API_URL,
    withCredentials: true,
});

const refreshClient = axios.create({
    baseURL: env.API_URL,
    withCredentials: true,
});

let refreshPromise: Promise<string> | null = null;

http.interceptors.request.use((config) => {
    const token = getAccessToken();
    if (token) {
        config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
});

http.interceptors.response.use(
    (response) => response,
    async (error: AxiosError) => {
        const originalRequest = error.config as RetriableRequestConfig | undefined;

        if (!originalRequest || error.response?.status !== 401 || originalRequest._retry) {
            return Promise.reject(error);
        }
        if (originalRequest.url?.includes("/auth/login")) {
            return Promise.reject(error);
        }

        // Avoid recursive refresh when refresh endpoint itself returns 401.
        if (originalRequest.url?.includes("/auth/refresh")) {
            clearAccessToken();
            window.location.assign("/login");
            return Promise.reject(error);
        }

        originalRequest._retry = true;

        try {
            refreshPromise ??= refreshClient
                .post<{ accessToken: string }>("/auth/refresh")
                .then((res) => {
                    const nextToken = res.data.accessToken;
                    setAccessToken(nextToken);
                    return nextToken;
                })
                .finally(() => {
                    refreshPromise = null;
                });

            const nextToken = await refreshPromise;
            originalRequest.headers.Authorization = `Bearer ${nextToken}`;
            return http(originalRequest);
        } catch (refreshError) {
            clearAccessToken();
            window.location.assign("/login");
            return Promise.reject(refreshError);
        }
    }
);
