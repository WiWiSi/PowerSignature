import { Navigate } from "react-router-dom";
import {useAppDispatch, useAppSelector} from "@/app/store/hooks";
import { isTokenExpired } from "@/shared/lib/jwt";
import {type JSX, useEffect, useState} from "react";
import {refresh} from "@/features/auth/api.ts";
import {logout, setAccessTokenOnly} from "@/features/auth/model.ts";
import {Spin} from "antd";


// RequireAuth Пускает только если пользователь авторизован Иначе: <Navigate to="/login" replace />

export function RequireAuth({ children }: { children: JSX.Element }) {
    const dispatch = useAppDispatch();
    const token = useAppSelector((s) => s.auth.accessToken);

    const [isChecking, setIsChecking] = useState(true);
    const [isAuthorized, setIsAuthorized] = useState(false);

    useEffect(() => {
        let cancelled = false;

        async function checkAuth() {
            if (token && !isTokenExpired(token)) {
                if (!cancelled) {
                    setIsAuthorized(true);
                    setIsChecking(false);
                }
                return;
            }

            try {

                const data = await refresh();

                if (!cancelled) {
                    dispatch(setAccessTokenOnly(data.accessToken));
                    setIsAuthorized(true);
                }
            } catch {
                if (!cancelled) {
                    dispatch(logout());
                    setIsAuthorized(false);
                }
            } finally {
                if (!cancelled) {
                    setIsChecking(false);
                }
            }
        }

        checkAuth();

        return () => {
            cancelled = true;
        };
    }, [token, dispatch]);

    if (isChecking) {
        return (
            <div style={{ minHeight: "100vh", display: "grid", placeItems: "center" }}>
                <Spin size="large" />
            </div>
        );
    }

    return isAuthorized ? children : <Navigate to="/login" replace />;
}

//RequireGuest Наоборот: пускает только неавторизованных. Если пользователь уже вошёл, он не должен видеть логин-страницу.

export function RequireGuest({ children }: { children: JSX.Element }) {
    const token = useAppSelector((s) => s.auth.accessToken);

    const isAuth = token && !isTokenExpired(token);

    return isAuth ? <Navigate to="/" replace /> : children;
}
// export function RequireAdmin({ children }: { children: JSX.Element }) {
//     const roleCode = useAppSelector((s) => s.auth.roleCode);
//     return roleCode === "admin" ? children : <Navigate to="/403" replace />;
// }
export function RequireAdmin({ children }: { children: JSX.Element }) {
    const accessToken = useAppSelector((s) => s.auth.accessToken);
    const roleCode = useAppSelector((s) => s.auth.roleCode);

    if (!accessToken) {
        return <Navigate to="/login" replace />;
    }

    if (roleCode !== "admin") {
        return <Navigate to="/403" replace />;
    }

    return children;
}