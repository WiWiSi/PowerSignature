# 10 Разработка веб-приложения

## 10.1 Структура приложения и используемые библиотеки

Веб-приложение реализовано как одностраничное клиентское приложение на базе `React 19` и `TypeScript`. В качестве сборщика используется `Vite`, что обеспечивает быстрый запуск проекта в режиме разработки и оптимизированную production-сборку. Архитектура проекта построена по модульному принципу: страницы расположены в каталоге `pages`, прикладные модули в `features`, общие инструменты и инфраструктура в `shared`, а глобальная конфигурация приложения в `app`.

Основные каталоги проекта:

- `src/app` — инициализация приложения, провайдеры, маршрутизация, layout, store.
- `src/pages` — страницы верхнего уровня: авторизация, панель мониторинга, оборудование, аналитика и др.
- `src/features` — бизнес-модули приложения: `auth`, `dashboard`, `devices`, `analytics`, `monitoring`, `users`.
- `src/shared` — общий HTTP-клиент, конфигурация окружения, работа с токенами и локальным хранилищем.

В проекте использованы следующие библиотеки:

- `react`, `react-dom` — построение пользовательского интерфейса.
- `react-router-dom` — маршрутизация и защита маршрутов.
- `@reduxjs/toolkit`, `react-redux` — хранение состояния авторизации и темы.
- `@tanstack/react-query` — загрузка, кэширование и повторное использование серверных данных.
- `axios` — выполнение HTTP-запросов к backend API.
- `antd` и `@ant-design/icons` — готовые UI-компоненты и иконки.
- `@antv/g2`, `recharts` — визуализация аналитических данных.
- `framer-motion` — анимация страниц и блоков интерфейса.

Композиция провайдеров в точке входа показывает базовую структуру приложения:

```tsx
import { Provider as ReduxProvider } from "react-redux";
import { store } from "@/app/store/store";
import { AntdProvider } from "@/app/providers/AntdProvider";
import { RouterProvider } from "@/app/providers/RouterProvider";
import { QueryClientProvider } from "@tanstack/react-query";
import { queryClient } from "@/shared/api/query.ts";

export function App() {
    return (
        <ReduxProvider store={store}>
            <QueryClientProvider client={queryClient}>
                <AntdProvider>
                    <RouterProvider />
                </AntdProvider>
            </QueryClientProvider>
        </ReduxProvider>
    );
}
```

Файл: `src/app/index.tsx`.

Для хранения глобального состояния используется `Redux Toolkit`. В store вынесены данные авторизации и тема интерфейса:

```tsx
import { configureStore } from "@reduxjs/toolkit";
import { authReducer } from "@/features/auth/model";
import { themeReducer } from "@/features/theme/model/themeSlice.ts";

export const store = configureStore({
    reducer: {
        auth: authReducer,
        theme: themeReducer,
    }
});
```

Файл: `src/app/store/store.ts`.

Маршрутизация построена через `createBrowserRouter`. Для защищённых разделов применяются route guards:

```tsx
export const router = createBrowserRouter([
    {
        path: "/login",
        element: (
            <RequireGuest>
                <LoginPage />
            </RequireGuest>
        ),
    },
    {
        path: "/",
        element: (
            <RequireAuth>
                <AppLayout />
            </RequireAuth>
        ),
        children: [
            { index: true, element: <DashboardPage /> },
            { path: "/devices", element: <DevicesPage /> },
            { path: "/analysis", element: <AnalysisPage /> },
            { path: "/analytics", element: <AnalyticsPage /> }
        ]
    }
]);
```

Файл: `src/app/router/routes.tsx`.

## 10.2 Реализация страницы авторизации

Страница авторизации предназначена для входа пользователя в систему мониторинга. Она состоит из двух частей: визуальной оболочки страницы `LoginPage` и формы входа `LoginForm`. В интерфейсе использованы компоненты `Ant Design`, а для анимации появления формы — `framer-motion`.

При отправке формы выполняется запрос на backend, после чего данные пользователя и токен доступа сохраняются в глобальном состоянии приложения и в браузерном хранилище. Дополнительно реализован режим `remember me`, определяющий, где хранить токен: в `localStorage` или `sessionStorage`.

Ключевой фрагмент обработки входа:

```tsx
<Form
    disabled={loading}
    layout="vertical"
    initialValues={{ remember: true }}
    onFinish={async (values: LoginFormValues) => {
        if (loading) return;
        const loginValue = values.login.trim();
        try {
            setLoading(true);
            const data = await login({
                login: loginValue,
                password: values.password,
            });
            dispatch(
                setSession({
                    userId: data.userId,
                    lastName: data.lastName,
                    firstName: data.firstName,
                    surname: data.surname ?? "",
                    roleName: data.roleName,
                    roleCode: data.roleCode,
                    accessToken: data.accessToken,
                    remember: values.remember,
                })
            );
            navigate("/", { replace: true });
        } catch (error) {
            if (axios.isAxiosError(error) && error.response?.status === 401) {
                message.error("Неверный логин или пароль");
            } else {
                message.error("Не удалось войти. Проверьте подключение и попробуйте снова");
            }
        } finally {
            setLoading(false);
        }
    }}
>
```

Файл: `src/features/auth/ui/LoginForm.tsx`.

Логика хранения сессии вынесена в `auth/model.ts` и `shared/lib/storage.ts`. Это позволило разделить ответственность между UI-уровнем и инфраструктурой хранения данных:

```tsx
setSession(
    state,
    action: PayloadAction<{
        userId: string;
        lastName: string;
        firstName: string;
        surname: string;
        roleName: string;
        roleCode: string;
        accessToken: string;
        remember?: boolean;
    }>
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
}
```

Файл: `src/features/auth/model.ts`.

Для защищённого доступа к разделам приложения реализован механизм проверки токена и автоматического обновления сессии:

```tsx
export function RequireAuth({ children }: { children: JSX.Element }) {
    const dispatch = useAppDispatch();
    const token = useAppSelector((s) => s.auth.accessToken);

    useEffect(() => {
        async function checkAuth() {
            if (token && !isTokenExpired(token)) {
                setIsAuthorized(true);
                setIsChecking(false);
                return;
            }

            try {
                const data = await refresh();
                dispatch(setAccessTokenOnly(data.accessToken));
                setIsAuthorized(true);
            } catch {
                dispatch(logout());
                setIsAuthorized(false);
            } finally {
                setIsChecking(false);
            }
        }

        checkAuth();
    }, [token, dispatch]);
}
```

Файл: `src/app/router/guards.tsx`.

Также важную роль играет общий HTTP-клиент с `axios`-interceptor, который автоматически добавляет токен к запросам и повторяет запрос после обновления access token:

```tsx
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

        originalRequest._retry = true;

        try {
            refreshPromise ??= refreshClient
                .post<{ accessToken: string }>("/auth/refresh")
                .then((res) => {
                    const nextToken = res.data.accessToken;
                    setAccessToken(nextToken);
                    return nextToken;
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
```

Файл: `src/shared/api/http.ts`.

## 10.3 Реализация главной панели мониторинга

Главная панель мониторинга реализована в модуле `dashboard`. Её задача — предоставить пользователю краткую сводку о текущем состоянии системы: количество подключённых устройств, число предупреждений, общее количество оборудования и количество неопознанных циклов.

Получение данных выполнено через `React Query`, что позволило централизованно управлять загрузкой, кэшированием и временем актуальности данных:

```tsx
const { data: dashboardInfo = [] } = useQuery({
    queryKey: dashboardQueryKeys.info(),
    queryFn: getInfoDashboards,
    staleTime: 60_000,
    gcTime: 10 * 60_000,
    refetchOnWindowFocus: false,
});

const dashboardInfoItem = dashboardInfo[0];

const cards = useMemo(
    () => [
        { ...cardsBase[0], value: dashboardInfoItem?.countConnect ?? 0 },
        { ...cardsBase[1], value: dashboardInfoItem?.warning ?? 0 },
        { ...cardsBase[2], value: dashboardInfoItem?.countMachines ?? 0 },
        { ...cardsBase[3], value: dashboardInfoItem?.unknownCycles ?? 0 },
    ],
    [dashboardInfoItem]
);
```

Файл: `src/features/dashboard/ui/DashboardForm.tsx`.

Для визуализации распределения состояний оборудования используется библиотека `@antv/g2`. На основе данных backend формируется кольцевая диаграмма:

```tsx
useEffect(() => {
    if (!donutChartRef.current) return;

    const chart = new Chart({
        container: donutChartRef.current,
        autoFit: true,
        height: 280,
        padding: 0,
    });

    chart.coordinate({
        type: "theta",
        outerRadius: 0.9,
        innerRadius: 0.68,
    });

    chart
        .interval()
        .data(chartData)
        .transform({ type: "stackY" })
        .encode("y", "count")
        .encode("color", "item")
        .scale("color", {
            domain: chartData.map((item) => item.item),
            range: chartData.map((item, index) => getStatusColor(item.item, index)),
        })
        .legend(false)
        .style("radius", 8)
        .style("stroke", "#ffffff")
        .style("lineWidth", 3);

    chart.render();
    return () => chart.destroy();
}, [chartData]);
```

Преимуществом данного решения является то, что панель мониторинга объединяет агрегированные числовые показатели и наглядную визуализацию. За счёт этого пользователь сразу получает как общую сводку, так и представление о структуре состояний оборудования.

## 10.4 Реализация раздела управления оборудованием и контроллерами

Раздел управления оборудованием является одним из наиболее функционально насыщенных модулей системы. Он реализован в `features/devices` и содержит:

- загрузку реестра оборудования;
- загрузку списка непривязанных контроллеров;
- отображение таблицы оборудования с фильтрацией;
- добавление нового оборудования;
- создание новых типов оборудования;
- привязку и перепривязку контроллеров;
- отображение списка контроллеров в ожидании.

Исходные данные поступают из нескольких API-источников, после чего объединяются в единое представление на клиенте:

```tsx
const {
    data: equipmentRegister = [],
    isPending: equipmentLoading,
    error: equipmentLoadError,
} = useQuery({
    queryKey: devicesQueryKeys.register(),
    queryFn: getEquipmentRegister,
});

const mappedEquipmentRegister = useMemo(
    () => mapEquipmentRegister(equipmentRegister),
    [equipmentRegister]
);

useEffect(() => {
    const load = async () => {
        const [waitingControllersResult, workshopsResult] = await Promise.allSettled([
            getWaitingControllers(),
            getListWorkshopSection(),
        ]);

        const mapped = mappedEquipmentRegister;
        const mergedControllers = new Map(
            mapped.controllers.map((controller) => [controller.id, controller])
        );

        if (waitingControllersResult.status === "fulfilled") {
            const waitingControllers = mapWaitingControllers(waitingControllersResult.value);
            for (const controller of waitingControllers) {
                if (!mergedControllers.has(controller.id)) {
                    mergedControllers.set(controller.id, controller);
                }
            }
        }

        setEquipment(mapped.equipment);
        setControllers(Array.from(mergedControllers.values()));
    };

    void load();
}, [mappedEquipmentRegister]);
```

Файл: `src/features/devices/ui/DevicesForm.tsx`.

Такой подход позволил объединить контроллеры, уже присутствующие в реестре, и контроллеры, обнаруженные в сети, но ещё не связанные с оборудованием.

Добавление нового оборудования выполняется через форму с валидацией и последующим обновлением кэша запросов:

```tsx
const handleAddEquipment = async () => {
    const values = await equipmentForm.validateFields();
    const selectedMachineType = machineTypeOptions.find(
        (option) => option.value === values.typeId
    );
    const workshopSelection = parseWorkshopSelection(values.workshopSection);

    await addMachineMutation.mutateAsync({
        PName: values.name,
        PInventoryName: values.inventoryNumber,
        PTypeName: selectedMachineType?.typeName ?? values.typeId,
        PWorkshopName: workshopSelection.workshopName,
        PSectionName: workshopSelection.sectionName,
    });

    await Promise.all([
        queryClient.invalidateQueries({ queryKey: devicesQueryKeys.register() }),
        queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingMachines() }),
    ]);

    equipmentForm.resetFields();
    setEquipmentModalOpen(false);
    message.success("Оборудование добавлено");
};
```

Привязка и смена привязки контроллера реализованы как отдельный сценарий с использованием `useMutation`:

```tsx
const handleBindController = async () => {
    const values = await bindingForm.validateFields();
    const isChangeBinding = !bindingFromWaitingCard && Boolean(initialBindingId);

    if (isChangeBinding && initialBindingId) {
        await changeBindingMutation.mutateAsync({
            PId: initialBindingId,
            PMachineId: initialBindingMachineId ?? values.equipmentId,
            PMicrocontrollerId: values.controllerId,
        });

        await Promise.all([
            queryClient.invalidateQueries({ queryKey: devicesQueryKeys.register() }),
            queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingController() }),
            queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingMachines() }),
        ]);

        message.success("Привязка обновлена");
        return;
    }

    await addBindingMutation.mutateAsync({
        PMachineId: values.equipmentId,
        PMicrocontrollerId: values.controllerId,
    });

    await Promise.all([
        queryClient.invalidateQueries({ queryKey: devicesQueryKeys.register() }),
        queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingController() }),
        queryClient.invalidateQueries({ queryKey: devicesQueryKeys.waitingMachines() }),
    ]);

    message.success("Контроллер привязан");
};
```

Для отображения оборудования используется таблица `Ant Design` с фильтрацией по статусу, цеху, типу и наличию привязанного контроллера:

```tsx
const equipmentColumns: ColumnsType<EquipmentItem> = [
    {
        title: "Статус",
        dataIndex: "status",
        key: "status",
        filters: equipmentStatusOptions.map((item) => ({ text: item.label, value: item.value })),
        filteredValue: equipmentColumnFilters.status.length ? equipmentColumnFilters.status : null,
        render: (status: DeviceStatus) => {
            const meta = equipmentStatusMeta[status];
            return <Tag color={meta.color}>{meta.label}</Tag>;
        },
    },
    {
        title: "Цех",
        dataIndex: "shop",
        key: "shop",
        filters: equipmentShopOptions,
        filterMode: "tree",
        filteredValue: equipmentColumnFilters.shop.length ? equipmentColumnFilters.shop : null,
    },
    {
        title: "Микроконтроллер",
        dataIndex: "controllerId",
        key: "controllerBinding",
        filters: [
            { text: "Привязан", value: "bound" },
            { text: "Не привязан", value: "unbound" },
        ],
        render: (controllerId?: string) => {
            if (!controllerId) return <Tag color="processing">Не прикреплён</Tag>;
            const controller = controllerMap.get(controllerId);
            if (!controller) return <Text type="secondary">Нет данных</Text>;
            return <Text strong>{controller.name}</Text>;
        },
    },
];
```

Файл: `src/features/devices/ui/components/EquipmentTable.tsx`.

В правой части интерфейса дополнительно выводится список контроллеров в ожидании. Это позволяет оператору быстро увидеть устройства, обнаруженные в сети, но ещё не включённые в технологический контур.

## 10.5 Реализация аналитики и экспорта отчетов

Модуль аналитики реализован в `features/analytics`. Его назначение — формирование сводных показателей по предприятию, визуализация загрузки оборудования и предоставление механизма выгрузки отчетов.

Для получения аналитических данных используется отдельный API-запрос:

```tsx
export async function fetchEnterpriseAnalytics(
    body: EnterpriseAnalyticsRequest
): Promise<EnterpriseAnalyticsResponse> {
    const { data } = await http.post<EnterpriseAnalyticsResponse>(
        "/api/enterprise-analytics",
        body
    );
    return data;
}
```

Файл: `src/features/analytics/api.ts`.

Загрузка аналитики в интерфейсе выполнена через `React Query`:

```tsx
const analyticsQuery = useQuery({
    queryKey: analyticsQueryKeys.enterprise(analyticsFilters),
    queryFn: () => fetchEnterpriseAnalytics(analyticsFilters),
    placeholderData: (previousData) => previousData,
});
```

Это позволяет сохранять предыдущее состояние данных на экране во время обновления фильтров, что делает работу интерфейса визуально стабильной.

Для построения диаграмм снова используется `@antv/g2`. Ниже приведён пример формирования столбчатой диаграммы загрузки:

```tsx
const chart = new Chart({
    container: barChartRef.current,
    autoFit: true,
    height: 300,
    paddingTop: 12,
    paddingLeft: 24,
    paddingBottom: 32,
    paddingRight: isEnterpriseMode ? 12 : 18,
});

chart.options({
    type: "interval",
    data: barData,
    encode: {
        x: "name",
        y: "utilization",
        color: () => "#2563eb",
    },
    axis: {
        x: {
            title: false,
            labelFormatter: (value: string) =>
                isEnterpriseMode ? value : shortenLabel(value, 24),
        },
        y: { title: false, labelFormatter: (value: string) => `${value}%` },
    },
    style: {
        maxWidth: 48,
        radiusTopLeft: 8,
        radiusTopRight: 8,
    },
});

chart.render();
```

Функциональность экспорта отчетов построена на отправке параметров отчёта на сервер и получении бинарного файла в формате `Blob`:

```tsx
export async function exportReport(request: ReportExportRequest): Promise<Blob> {
    const response = await http.post("/api/reports/export", request, {
        responseType: "blob",
    });

    return response.data;
}
```

После получения файла выполняется программная загрузка отчёта в браузере:

```tsx
const downloadBlob = (blob: Blob, fileName: string) => {
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
};
```

При нажатии пользователем на кнопку экспорта формируется запрос с текущими фильтрами аналитики:

```tsx
const handleExportPdf = () => {
    const request: ReportExportRequest = {
        reportType: "enterpriseAnalytics",
        format: "pdf",
        dateFrom,
        dateTo,
        workshopId: analyticsFilters.workshopId,
        machineTypeId: analyticsFilters.machineTypeId,
    };

    exportReportMutation.mutate(request);
};
```

Файл: `src/features/analytics/ui/AnalyticsForm.tsx`.

Таким образом, модуль аналитики выполняет сразу несколько задач:

- собирает агрегированные показатели по выбранному периоду;
- визуализирует загрузку и структуру работы оборудования;
- учитывает фильтры пользователя;
- позволяет выгружать итоговый PDF-отчёт.

## Вывод по разделу

В ходе разработки веб-приложения была реализована клиентская часть системы мониторинга оборудования на базе современных frontend-технологий. Архитектура приложения построена по модульному принципу, что упростило масштабирование проекта и разделение логики по предметным областям. Реализованы механизмы авторизации, защищённой маршрутизации, мониторинговой панели, управления оборудованием и контроллерами, а также аналитики с экспортом отчетов. Использование `React Query`, `Redux Toolkit`, `Ant Design`, `axios` и `@antv/g2` позволило обеспечить удобный интерфейс, централизованную работу с данными и наглядное представление производственной информации.
