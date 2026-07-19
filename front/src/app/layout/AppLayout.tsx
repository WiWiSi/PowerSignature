import { type Key, type ReactNode, useMemo, useState } from "react";
import {
    BarChartOutlined,
    BellOutlined,
    DesktopOutlined, FormOutlined,
    HighlightOutlined,
    HistoryOutlined,
    HomeOutlined,
    LineChartOutlined,
    LogoutOutlined,
    MoonOutlined,
    SearchOutlined,
    SettingOutlined,
    SlidersOutlined,
    SunOutlined,
    TeamOutlined,
    UserOutlined,
} from "@ant-design/icons";
import { AutoComplete, type MenuProps, Switch } from "antd";
import {
    Avatar,
    Badge,
    Button,
    Dropdown,
    Layout,
    Menu,
    Popover,
    Space,
    Typography,
    message,
    theme,
} from "antd";
import { Outlet, useLocation, useNavigate } from "react-router-dom";
import { http } from "@/shared/api/http";
import { clearAccessToken } from "@/shared/lib/storage";
import { useAppDispatch, useAppSelector } from "@/app/store/hooks";
import { logout } from "@/features/auth/model";
import { toggleTheme } from "@/features/theme/model/themeSlice";

const { Header, Content, Sider } = Layout;
const { Title, Text } = Typography;
type MenuItem = Required<MenuProps>["items"][number];
type SearchTarget = {
    key: string;
    title: string;
    hint: string;
    path: string;
    keywords: string[];
};

const systemSearchTargets: SearchTarget[] = [
    {
        key: "dashboard",
        title: "Главная",
        hint: "Сводка по системе",
        path: "/",
        keywords: ["главная", "дашборд", "сводка", "обзор"],
    },
    {
        key: "devices",
        title: "Устройства",
        hint: "Реестр оборудования и контроллеров",
        path: "/devices",
        keywords: ["устройства", "оборудование", "контроллер", "привязка"],
    },
    {
        key: "monitoring",
        title: "Мониторинг",
        hint: "Графики мониторинга и текущее состояние",
        path: "/monitoring",
        keywords: ["мониторинг", "график", "сигнал", "тренд"],
    },
    {
        key: "analysis",
        title: "Анализ",
        hint: "Аналитические графики и метрики",
        path: "/analysis",
        keywords: ["анализ", "метрики", "dtw", "сходство", "стабильность"],
    },
    {
        key: "users",
        title: "Пользователи",
        hint: "Реестр пользователей, фильтры и роли",
        path: "/users",
        keywords: ["пользователи", "роль", "участки", "фио", "таблица"],
    },
    {
        key: "log",
        title: "Журнал событий",
        hint: "События системы и история операций",
        path: "/log",
        keywords: ["журнал", "события", "история", "лог"],
    },
    {
        key: "profile",
        title: "Профиль",
        hint: "Данные текущего пользователя",
        path: "/profile",
        keywords: ["профиль", "аккаунт", "пользователь"],
    },
    {
        key: "enterprise-analytics",
        title: "Аналитика предприятия",
        hint: "Сводные показатели по цехам и оборудованию",
        path: "/analytics",
        keywords: ["аналитика", "предприятие", "цех", "загрузка", "unknown", "confidence"],
    },
    {
        key: "settings",
        title: "Настройки",
        hint: "Параметры приложения",
        path: "/setting",
        keywords: ["настройки", "параметры", "конфигурация", "тема"],
    },
];

const normalizeSearchText = (value: string) => value.trim().toLowerCase();

function getItem(
    label: ReactNode,
    key: Key,
    icon?: ReactNode,
    children?: MenuItem[]
): MenuItem {
    return {
        key,
        icon,
        children,
        label,
    } as MenuItem;
}

const pageTitles: Record<string, string> = {
    "/": "Главная",
    "/devices": "Устройства",
    "/monitoring": "Мониторинг",
    "/analysis": "Анализ",
    "/log": "Журнал событий",
    "/profile": "Профиль",
    "/setting": "Настройки",
    "/users": "Пользователи",
    "/pattern": "Паттерны",
    "/analytics": "Аналитика предприятия",
    "/enterprise-analytics": "Аналитика предприятия"
};

const notificationContent = (
    <div style={{ minWidth: 280 }}>
        <Text strong style={{ display: "block", marginBottom: 10 }}>
            Уведомления
        </Text>

        <div
            style={{
                padding: "10px 0",
                display: "flex",
                flexDirection: "column",
                gap: 6,
            }}
        >
            <Text>Пока новых уведомлений нет</Text>
            <Text type="secondary" style={{ fontSize: 12 }}>
                Здесь будут системные события и важные оповещения.
            </Text>
        </div>
    </div>
);

export function AppLayout() {
    const navigate = useNavigate();
    const location = useLocation();
    const dispatch = useAppDispatch();
    const mode = useAppSelector((state) => state.theme.mode);
    const isDark = mode === "dark";
    const {lastName, firstName, surname, roleName} = useAppSelector((state) => state.auth);
    const fullName = `${lastName} ${firstName} ${surname}`;
    const roleCode = useAppSelector((s) => s.auth.roleCode);
    const isAdmin = roleCode === "admin";
    const isAdminOperator = roleCode === "admin" || roleCode === "operator";
    const menuItems: MenuItem[] = [
        getItem("Главная", "/", <HomeOutlined />),
        ...(isAdmin? [getItem("Устройства", "/devices", <DesktopOutlined />)] : []),
        getItem("Мониторинг", "/monitoring", <LineChartOutlined />),
        getItem("Анализ", "/analysis", <SlidersOutlined />),
        ...(isAdmin? [getItem("Пользователи", "/users", <TeamOutlined />)] : []),
        ...(isAdmin? [getItem("Паттерны", "/pattern", <FormOutlined />)] : []),
        getItem("Аналитика", "/analytics", <BarChartOutlined />),
        ...(isAdminOperator? [getItem("Журнал событий", "/log", <HistoryOutlined />)] : []),


    ];
    const {
        token: {
            colorBgContainer,
            colorBorderSecondary,
            colorPrimary,
            colorTextSecondary,
        },
    } = theme.useToken();
    const layoutBackground = isDark
        ? "linear-gradient(180deg, #0b1220 0%, #0e1628 48%, #111c31 100%)"
        : "linear-gradient(180deg, #f8fafc 0%, #f3f6fb 48%, #eef3f9 100%)";
    const panelShadow = isDark
        ? "0 12px 36px rgba(2, 6, 23, 0.45)"
        : "0 10px 35px rgba(15, 23, 42, 0.05)";
    const softSurface = isDark ? "rgba(148, 163, 184, 0.12)" : "rgba(15, 23, 42, 0.035)";

    const currentPageTitle =
        location.pathname === "/analytics" || location.pathname === "/enterprise-analytics"
            ? "Аналитика предприятия"
            : pageTitles[location.pathname] ?? "Раздел";

    const [systemSearchQuery, setSystemSearchQuery] = useState("");

    const searchMatches = useMemo(() => {
        const query = normalizeSearchText(systemSearchQuery);
        if (!query) return [];

        const scored = systemSearchTargets
            .map((target) => {
                const title = normalizeSearchText(target.title);
                const hint = normalizeSearchText(target.hint);
                const keywords = target.keywords.map(normalizeSearchText);

                let score = 0;
                if (title === query) score += 100;
                if (title.startsWith(query)) score += 60;
                if (title.includes(query)) score += 40;
                if (hint.includes(query)) score += 20;
                if (keywords.some((keyword) => keyword.startsWith(query))) score += 30;
                if (keywords.some((keyword) => keyword.includes(query))) score += 15;

                return { target, score };
            })
            .filter((item) => item.score > 0)
            .sort((a, b) => b.score - a.score)
            .slice(0, 7);

        return scored.map(({ target }) => target);
    }, [systemSearchQuery]);

    const searchOptions = useMemo(
        () =>
            searchMatches.map((target) => ({
                value: target.path,
                label: (
                    <div>
                        <div style={{ fontWeight: 600 }}>{target.title}</div>
                        <Text type="secondary" style={{ fontSize: 12 }}>
                            {target.hint}
                        </Text>
                    </div>
                ),
            })),
        [searchMatches]
    );

    const handleSystemSearchSelect = (path: string) => {
        setSystemSearchQuery("");
        navigate(path);
    };

    const handleLogout = async () => {
        try {
            await http.post("/auth/logout");
        } catch {
            message.warning("Не удалось корректно завершить сессию на сервере");
        } finally {
            clearAccessToken();
            dispatch(logout());
            navigate("/login", { replace: true });
        }
    };

    const profileItems: MenuProps["items"] = [
        {
            key: "profile",
            icon: <UserOutlined />,
            label: "Профиль",
            onClick: () => navigate("/profile"),
        },
        {
            key: "setting",
            icon: <SettingOutlined />,
            label: "Настройки",
            onClick: () => navigate("/setting"),
        },
        {
            type: "divider",
        },
        {
            key: "theme",
            label: (
                <div
                    onClick={(e) => e.stopPropagation()}
                    style={{
                        display: "flex",
                        alignItems: "center",
                        justifyContent: "space-between",
                        gap: 12,
                        minWidth: 170,
                    }}
                >
                    <Space size={10}>
                        <HighlightOutlined />
                        <span>Тема</span>
                    </Space>

                    <Switch
                        size="small"
                        checked={isDark}
                        onChange={() => dispatch(toggleTheme())}
                        checkedChildren={<MoonOutlined />}
                        unCheckedChildren={<SunOutlined />}
                    />
                </div>
            ),
        },
        {
            type: "divider",
        },
        {
            key: "logout",
            danger: true,
            icon: <LogoutOutlined />,
            label: "Выйти",
            onClick: handleLogout,
        },
    ];

    return (
        <Layout
            style={{
                minHeight: "100vh",
                background: layoutBackground,
            }}
        >
            <Sider
                width={264}
                theme={isDark ? "dark" : "light"}
                style={{
                    background: "transparent",
                    padding: 16,
                }}
            >
                <div
                    style={{
                        height: "calc(100vh - 32px)",
                        position: "sticky",
                        top: 16,
                        display: "flex",
                        flexDirection: "column",
                        background: colorBgContainer,
                        border: `1px solid ${colorBorderSecondary}`,
                        borderRadius: 28,
                        boxShadow: panelShadow,
                        overflow: "hidden",
                    }}
                >
                    <div style={{ padding: 16 }}>
                        <div
                            style={{
                                display: "flex",
                                alignItems: "center",
                                gap: 14,
                                padding: "14px 16px",
                                borderRadius: 22,
                                background: isDark
                                    ? `linear-gradient(135deg, ${colorPrimary}2b 0%, rgba(15,23,42,0.35) 100%)`
                                    : `linear-gradient(135deg, ${colorPrimary}16 0%, rgba(255,255,255,0.7) 100%)`,
                                border: `1px solid ${colorPrimary}22`,
                            }}
                        >
                            <div
                                style={{
                                    width: 46,
                                    height: 46,
                                    borderRadius: 16,
                                    display: "grid",
                                    placeItems: "center",
                                    background: isDark ? "rgba(15, 23, 42, 0.7)" : "#ffffff",
                                    boxShadow: isDark
                                        ? "0 6px 20px rgba(2, 6, 23, 0.42)"
                                        : "0 6px 20px rgba(15, 23, 42, 0.08)",
                                    flexShrink: 0,
                                }}
                            >
                                <img
                                    width={26}
                                    height={26}
                                    src="/technology.png"
                                    alt="technology"
                                    style={{ objectFit: "contain" }}
                                />
                            </div>

                            <div style={{ minWidth: 0 }}>
                                <Title
                                    level={5}
                                    style={{
                                        margin: 0,
                                        color: colorPrimary,
                                        lineHeight: 1.1,
                                    }}
                                >
                                    Power Signature
                                </Title>


                            </div>
                        </div>
                    </div>

                    <div
                        style={{
                            height: 1,
                            margin: "0 16px 10px",
                            background: isDark
                                ? "linear-gradient(90deg, transparent, rgba(148,163,184,0.2), transparent)"
                                : "linear-gradient(90deg, transparent, rgba(15,23,42,0.08), transparent)",
                        }}
                    />

                    <div style={{ padding: "2px 10px 0" }}>
                        <Menu
                            mode="inline"
                            selectedKeys={[location.pathname]}
                            items={menuItems}
                            onClick={({ key }) => navigate(String(key))}
                            style={{
                                border: "none",
                                background: "transparent",
                            }}
                            inlineIndent={18}
                        />
                    </div>

                    <div style={{ marginTop: "auto", padding: 16 }}>
                        <div
                            style={{
                                borderRadius: 20,
                                padding: 14,
                                background: isDark
                                    ? "linear-gradient(180deg, rgba(148,163,184,0.1) 0%, rgba(148,163,184,0.04) 100%)"
                                    : "linear-gradient(180deg, rgba(15,23,42,0.03) 0%, rgba(15,23,42,0.01) 100%)",
                                border: `1px solid ${colorBorderSecondary}`,
                            }}
                        >
                            <Text strong style={{ display: "block", marginBottom: 4 }}>
                                Система активна
                            </Text>
                            <Text type="secondary" style={{ fontSize: 12 }}>
                                Панель готова к просмотру устройств, событий и анализа.
                            </Text>
                        </div>
                    </div>
                </div>
            </Sider>

            <Layout style={{ background: "transparent" }}>
                <Header
                    style={{
                        height: 104,
                        padding: "16px 24px 0",
                        background: isDark ? "rgba(11, 18, 32, 0.72)" : "rgba(243, 246, 251, 0.75)",
                        position: "sticky",
                        top: 0,
                        zIndex: 100,
                        backdropFilter: "blur(10px)",
                    }}
                >
                    <div
                        style={{
                            height: 72,
                            padding: "0 18px 0 22px",
                            background: colorBgContainer,
                            border: `1px solid ${colorBorderSecondary}`,
                            borderRadius: 26,
                            boxShadow: panelShadow,
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "space-between",
                            gap: 16,
                        }}
                    >
                        <div
                            style={{
                                display: "flex",
                                alignItems: "center",
                                gap: 16,
                                minWidth: 0,
                                flex: 1,
                            }}
                        >
                            <div
                                style={{
                                    lineHeight: 1.1,
                                    minWidth: 0,
                                    maxWidth: 260,
                                    flexShrink: 1,
                                }}
                            >
                                <Text
                                    style={{
                                        display: "block",
                                        fontSize: 12,
                                        color: colorTextSecondary,
                                        marginBottom: 3,
                                    }}
                                >
                                    Раздел
                                </Text>

                                <div
                                    title={currentPageTitle}
                                    style={{
                                        fontSize: 18,
                                        fontWeight: 700,
                                        whiteSpace: "nowrap",
                                        overflow: "hidden",
                                        textOverflow: "ellipsis",
                                    }}
                                >
                                    {currentPageTitle}
                                </div>
                            </div>

                            <div
                                style={{
                                    width: 1,
                                    height: 36,
                                    background: colorBorderSecondary,
                                }}
                            />

                            <div
                                style={{
                                    flex: "1 1 340px",
                                    minWidth: 220,
                                    maxWidth: 420,
                                }}
                            >
                                <AutoComplete
                                    value={systemSearchQuery}
                                    options={searchOptions}
                                    onChange={setSystemSearchQuery}
                                    onSelect={handleSystemSearchSelect}
                                    open={Boolean(normalizeSearchText(systemSearchQuery)) && searchOptions.length > 0}
                                    notFoundContent={null}
                                    style={{ width: "100%" }}
                                    placeholder="Поиск по системе..."
                                    prefix={<SearchOutlined />}
                                />
                            </div>
                        </div>



                        <Space size={10} align="center">
                            <Popover
                                placement="bottomRight"
                                trigger="click"
                                content={notificationContent}
                            >
                                <Badge dot offset={[-6, 6]}>
                                    <Button
                                        shape="circle"
                                        size="large"
                                        type="text"
                                        icon={<BellOutlined />}
                                        style={{
                                            width: 46,
                                            height: 46,
                                            borderRadius: 14,
                                            background: softSurface,
                                            border: `1px solid ${colorBorderSecondary}`,
                                        }}
                                    />
                                </Badge>
                            </Popover>

                            <Dropdown
                                menu={{ items: profileItems }}
                                placement="bottomRight"
                                arrow
                            >
                                <Button
                                    type="text"
                                    style={{
                                        height: 50,
                                        paddingInline: 12,
                                        borderRadius: 18,
                                        background: softSurface,
                                        border: `1px solid ${colorBorderSecondary}`,
                                    }}
                                >
                                    <Space size={10}>
                                        <Avatar
                                            icon={<UserOutlined />}
                                            style={{
                                                boxShadow:
                                                    "0 4px 14px rgba(15, 23, 42, 0.08)",
                                            }}
                                        />

                                        <div
                                            style={{
                                                textAlign: "left",
                                                lineHeight: 1.1,
                                            }}
                                        >
                                            <div style={{ fontWeight: 600 }}>{fullName}</div>
                                            <Text
                                                type="secondary"
                                                style={{ fontSize: 12 }}
                                            >
                                                {roleName}
                                            </Text>
                                        </div>
                                    </Space>
                                </Button>
                            </Dropdown>
                        </Space>
                    </div>
                </Header>

                <Content style={{ padding: "24px 24px 20px 24px" }}>

                        <Outlet />

                </Content>
            </Layout>
        </Layout>
    );
}
