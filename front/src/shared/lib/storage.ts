const ACCESS_TOKEN_KEY = "access_token";
const SESSION_DATA_KEY = "auth_session_data";

export type StoredSessionData = {
    userId: string;
    lastName: string;
    firstName: string;
    surname: string;
    roleName: string;
    roleCode: string;
};

export function setAccessToken(token: string, persist = true) {
    if (persist) {
        localStorage.setItem(ACCESS_TOKEN_KEY, token);
        sessionStorage.removeItem(ACCESS_TOKEN_KEY);
        return;
    }

    sessionStorage.setItem(ACCESS_TOKEN_KEY, token);
    localStorage.removeItem(ACCESS_TOKEN_KEY);
}

export function getAccessToken() {
    return localStorage.getItem(ACCESS_TOKEN_KEY) ?? sessionStorage.getItem(ACCESS_TOKEN_KEY);
}

export function clearAccessToken() {
    localStorage.removeItem(ACCESS_TOKEN_KEY);
    sessionStorage.removeItem(ACCESS_TOKEN_KEY);
}

function getStorageByToken() {
    if (localStorage.getItem(ACCESS_TOKEN_KEY)) return localStorage;
    if (sessionStorage.getItem(ACCESS_TOKEN_KEY)) return sessionStorage;
    return localStorage;
}

export function setSessionData(data: StoredSessionData, persist = true) {
    const target = persist ? localStorage : sessionStorage;
    const fallback = persist ? sessionStorage : localStorage;
    target.setItem(SESSION_DATA_KEY, JSON.stringify(data));
    fallback.removeItem(SESSION_DATA_KEY);
}

export function getSessionData(): StoredSessionData | null {
    const raw =
        localStorage.getItem(SESSION_DATA_KEY) ?? sessionStorage.getItem(SESSION_DATA_KEY);
    if (!raw) return null;

    try {
        return JSON.parse(raw) as StoredSessionData;
    } catch {
        return null;
    }
}

export function clearSessionData() {
    localStorage.removeItem(SESSION_DATA_KEY);
    sessionStorage.removeItem(SESSION_DATA_KEY);
}

export function moveSessionDataToTokenStorage() {
    const data = getSessionData();
    if (!data) return;

    const target = getStorageByToken();
    const fallback = target === localStorage ? sessionStorage : localStorage;
    target.setItem(SESSION_DATA_KEY, JSON.stringify(data));
    fallback.removeItem(SESSION_DATA_KEY);
}
