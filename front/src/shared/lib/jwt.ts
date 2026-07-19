//Эта функция проверяет истёк ли JWT токен по времени (exp)
export function isTokenExpired(token: string | null): boolean {
    if (!token) return true;

    try {
        const payload = JSON.parse(atob(token.split(".")[1]));
        const exp = payload.exp;

        const now = Date.now() / 1000;

        return exp < now;
    } catch {
        return true;
    }
}