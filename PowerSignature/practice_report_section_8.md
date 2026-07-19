# 8 Серверная часть системы

## 8.1 Структура серверного приложения

Серверная часть проекта `PowerSignature` реализована как многослойное приложение на платформе `.NET`. Такое разделение упрощает сопровождение системы, так как каждый слой отвечает за ограниченный набор задач.

В проекте выделены следующие основные модули:

- `PowerSignature.Core` - точка входа приложения, конфигурация веб-сервера, HTTP- и WebSocket-эндпоинты;
- `PowerSignature.Application` - бизнес-логика, прикладные сервисы и DTO-модели;
- `PowerSignature.Domain` - доменные сущности предметной области;
- `PowerSignature.Infrastructure` - работа с PostgreSQL, RabbitMQ, Redis, S3 и внешними сервисами.

Запуск и регистрация основных компонентов выполняются в файле `Program.cs`. В нем подключаются хранилища, сервисы, аутентификация, CORS, WebSocket и фоновые подписчики RabbitMQ.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPersistence(builder.Configuration);
var rabbitMqEnabled = builder.Configuration.GetValue<bool>("RabbitMq:Enabled", true);

if (rabbitMqEnabled)
{
    builder.Services.AddHostedService<RabbitMqSubscribe>();
    builder.Services.AddHostedService<RabbitMqAnalysisResponseSubscribe>();
}

builder.Services.AddScoped<ProvisionService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UserManagementService>();
builder.Services.AddScoped<PatternChartService>();
builder.Services.AddScoped<PatternCompareChartService>();

builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", p => p.RequireRole("admin"));
});
```

Дополнительно в проекте используется механизм модульного подключения эндпоинтов. Все классы, реализующие интерфейс `IEndpointModule`, автоматически обнаруживаются и подключаются при запуске приложения.

```csharp
public static void MapEndpointModules(this WebApplication app)
{
    var modules = Assembly.GetExecutingAssembly()
        .GetTypes()
        .Where(t => typeof(IEndpointModule).IsAssignableFrom(t)
                    && t is { IsAbstract: false, IsInterface: false })
        .Select(t => (IEndpointModule)Activator.CreateInstance(t)!)
        .ToList();

    foreach (var module in modules)
        module.MapEndpoints(app);
}
```

Таким образом, серверное приложение имеет четкую слоистую архитектуру: слой представления принимает запросы, прикладной слой реализует сценарии работы, а инфраструктурный слой обеспечивает взаимодействие с внешними системами.

## 8.2 Реализация REST API

REST API реализован с использованием подхода `Minimal API`. Эндпоинты сгруппированы по функциональным областям: авторизация, работа с пользователями, регистрами оборудования, шаблонами, отчетами и автоматической регистрацией контроллеров.

Пример реализации эндпоинтов авторизации:

```csharp
var group = app.MapGroup("/auth");

group.MapPost("/login", async (
    HttpContext ctx,
    AuthService auth,
    IOptions<JwtOptions> jwtOptions,
    LoginRequest req,
    CancellationToken ct) =>
{
    var res = await auth.LoginAsync(req, ct);
    if (res is null)
        return Results.Unauthorized();

    ctx.Response.Cookies.Append(
        "refreshToken",
        res.RefreshToken,
        new CookieOptions
        {
            HttpOnly = true,
            Secure = false,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(jwtOptions.Value.RefreshTokenDays)
        });

    return Results.Ok(new
    {
        res.UserId,
        res.LastName,
        res.FirstName,
        res.Surname,
        res.RoleName,
        res.RoleCode,
        res.AccessToken
    });
});
```

Для защиты API используется JWT-аутентификация и разграничение доступа по ролям. Настройка проверки токенов вынесена в отдельное расширение:

```csharp
services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt["SigningKey"]!)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
```

Для разных категорий запросов применяются разные политики доступа. Например, общие регистры доступны авторизованным пользователям, а операции по изменению состава оборудования доступны только администраторам.

```csharp
var group = app.MapGroup("/api").RequireAuthorization("AdminOnly");

group.MapPost("/add-machines",
    async (AddMachines request, IAddMachinesRepository repo, CancellationToken ct) =>
    {
        await repo.ExecuteAddMachinesAsync(request, ct);
        return Results.Ok(new { success = true, message = "Выполнено" });
    });
```

Подход `Minimal API` позволил сократить объем шаблонного кода и при этом сохранить явное описание маршрутов, зависимостей и правил авторизации.

## 8.3 Реализация механизма автоматической регистрации микроконтроллеров

Для упрощения подключения новых устройств в системе реализован механизм автоматической регистрации микроконтроллеров. Устройство обращается к серверу по GET-запросу `/api/provision/{uid}`, передавая собственный идентификатор `uid`.

Эндпоинт регистрации вызывает прикладной сервис `ProvisionService`:

```csharp
group.MapGet("/provision/{uid}", async (string uid, ProvisionService service) =>
{
    var result = await service.ProvisionAsync(uid);
    string json = JsonSerializer.Serialize(result);
    return Results.Text(json, "application/json");
});
```

Внутри сервиса сначала выполняется поиск контроллера в базе данных. Если устройство еще не зарегистрировано, сервер:

1. формирует логин вида `device_<uid>`;
2. генерирует случайный пароль для подключения к RabbitMQ;
3. создает учетную запись в RabbitMQ;
4. назначает разрешения на публикацию данных;
5. генерирует секрет устройства и сохраняет его хэш в базе данных;
6. возвращает устройству параметры для подключения.

```csharp
if (microcontroller == null)
{
    var login = $"device_{uidString}";
    password = Guid.NewGuid().ToString("N");
    var topic = $"stm/{uidString}/data";
    var exchange = "stm_exchange";
    await _managementService.CreateUser(login, password);
    await _managementService.SetPermissions(login, topic);
    await _managementService.SetTopicPermissions(login, exchange);
    secret = GenerateMicrocontrollerSecret();
    var secretHashString = HashMicrocontrollerSecret(secret);
    microcontroller = new Microcontroller
    {
        Id = Guid.NewGuid(),
        Uid = uidBytes,
        Username = login,
        Secret = secretHashString,
        Topic = topic
    };
    await _repository.AddAsync(microcontroller);
    await _repository.SaveChangesAsync();
}
```

Для защиты секрета используется алгоритм `Argon2`, который считается устойчивым к перебору и подходит для хранения чувствительных данных.

```csharp
private static string HashMicrocontrollerSecret(byte[] secret)
{
    var config = new Argon2Config
    {
        Type = Argon2Type.DataIndependentAddressing,
        Version = Argon2Version.Nineteen,
        TimeCost = 4,
        MemoryCost = 65536,
        Lanes = 4,
        Threads = Environment.ProcessorCount,
        Password = secret,
        Salt = RandomNumberGenerator.GetBytes(16),
    };

    return Argon2.Hash(config);
}
```

В результате после первого обращения устройство автоматически получает все необходимые параметры для дальнейшей передачи телеметрии без ручного создания учетных записей администратором.

## 8.4 Прием и обработка телеметрии

Телеметрические данные от микроконтроллеров поступают через брокер сообщений RabbitMQ. На стороне сервера работает фоновая служба `RabbitMqSubscribe`, которая принимает сообщения, десериализует их и запускает дальнейшую обработку.

Подписчик получает JSON-сообщение, извлекает идентификатор устройства из маршрута и публикует окно сигнала в поток мониторинга:

```csharp
var stmMessage = JsonSerializer.Deserialize<SignalWindowMessage>(rawMessage, _jsonOptions);
var deviceId = ExtractDeviceId(routingKey);
var serverTs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
var sampledAt = DateTimeOffset.UtcNow;

await _monitoringSignatureStream.PublishWindowAsync(
    deviceId,
    stmMessage.Values,
    sampledAt,
    stoppingToken);
```

Для каждого устройства сервер хранит текущее состояние процесса обработки в Redis: идентификатор процесса, номер окна, время начала и время последнего обновления.

```csharp
public async Task SetAsync(
    ProcessStateDto state,
    CancellationToken cancellationToken = default)
{
    var db = _redis.GetDatabase(_options.DefaultDatabase);
    var key = BuildKey(state.DeviceId);
    var json = JsonSerializer.Serialize(state, _jsonOptions);

    await db.StringSetAsync(key, json, expiry: TimeSpan.FromHours(1));
}
```

Если для устройства еще нет активного процесса, создается новый идентификатор цикла обработки:

```csharp
if (processState is null)
{
    processState = new ProcessStateDto
    {
        DeviceId = deviceId,
        ProcessId = Guid.NewGuid(),
        WindowIndex = 0,
        StartedAt = serverTs,
        LastUpdatedAt = serverTs
    };
}
```

Окна телеметрии накапливаются в агрегированном состоянии процесса. После этого очередное окно отправляется в аналитический модуль для классификации.

```csharp
aggregation.Windows.Add([.. stmMessage.Values]);
await _processAggregationStore.SetAsync(aggregation, stoppingToken);

var analysisRequest = new AnalysisRequestMessage
{
    RequestId = Guid.NewGuid(),
    ProcessId = processState.ProcessId,
    WindowIndex = processState.WindowIndex,
    DeviceId = deviceId,
    SourceRoutingKey = routingKey,
    DeviceTsStart = stmMessage.TsStart,
    ServerTs = serverTs,
    SampleRateHz = stmMessage.SampleRateHz,
    Count = stmMessage.Count,
    Rms = stmMessage.Rms,
    Values = stmMessage.Values
};

await _rabbitMqPublisher.PublishAnalysisRequestAsync(analysisRequest, stoppingToken);
```

Дополнительно данные телеметрии передаются подключенным WebSocket-клиентам, что позволяет в реальном времени отображать текущий сигнал на пользовательском интерфейсе.

```csharp
var payload = JsonSerializer.Serialize(new
{
    equipmentId = key,
    activeProgram = leader.ActiveProgram,
    confidence = leader.Confidence,
    sample,
    amp,
    cycleId,
    sampledAt = sampledAtUtc,
});

await item.socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellationToken);
```

Таким образом, прием телеметрии реализован как потоковая асинхронная обработка, где данные одновременно сохраняют контекст обработки, отправляются на анализ и транслируются на клиентскую часть.

## 8.5 Интеграция с брокером сообщений RabbitMQ

RabbitMQ используется как промежуточный слой обмена сообщениями между микроконтроллерами, сервером и модулем анализа сигналов. Интеграция с брокером реализована в двух направлениях: публикация запросов на анализ и прием результатов анализа.

Публикация сообщения в очередь аналитики выполняется сервисом `RabbitMqPublisher`:

```csharp
await _channel!.QueueDeclareAsync(
    queue: _options.AnalysisRequestQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null,
    cancellationToken: cancellationToken
);

await _channel.BasicPublishAsync(
    exchange: "",
    routingKey: _options.AnalysisRequestQueue,
    mandatory: false,
    body: body,
    cancellationToken: cancellationToken
);
```

После обработки сигнала внешний аналитический модуль отправляет обратно результат классификации. Эти сообщения принимает фоновая служба `RabbitMqAnalysisResponseSubscribe`.

```csharp
var response = JsonSerializer.Deserialize<PythonAnalysisResponseMessage>(rawMessage, _jsonOptions);

aggregation.TotalWindows += 1;

if (response.IsUnknown)
{
    aggregation.UnknownWindows += 1;
}
else
{
    if (!aggregation.ClassWins.ContainsKey(response.PredictedClass))
        aggregation.ClassWins[response.PredictedClass] = 0;

    if (!aggregation.ClassSimilaritySums.ContainsKey(response.PredictedClass))
        aggregation.ClassSimilaritySums[response.PredictedClass] = 0.0;

    aggregation.ClassWins[response.PredictedClass] += 1;
    aggregation.ClassSimilaritySums[response.PredictedClass] += response.Similarity;
}
```

После накопления заданного количества окон сервер вычисляет итоговый результат производственного цикла, сохраняет его и очищает временное состояние из Redis.

```csharp
if (aggregation.TotalWindows >= _options.ProcessWindowCount)
{
    var finalResult = BuildCurrentLeader(aggregation);
    var rawUri = await _actualSignatureStorage.SaveFinalResultAsync(
        aggregation.DeviceId,
        aggregation.ProcessId,
        finalResult,
        aggregation,
        stoppingToken);

    await productionCycleResultRepository.SaveProductionCycleResultAsync(
        processId: aggregation.ProcessId,
        deviceUid: aggregation.DeviceId,
        startedAt: startedAtUtc,
        endedAt: endedAtUtc,
        predictedClass: finalResult.PredictedClass,
        isUnknown: finalResult.IsUnknown,
        confidence: finalResult.Confidence,
        rawUri: rawUri,
        cancellationToken: stoppingToken);
}
```

Отдельно реализовано взаимодействие с HTTP API RabbitMQ Management, которое используется при автоматической регистрации микроконтроллеров для создания учетных записей и настройки прав доступа.

```csharp
public async Task CreateUser(string username, string password)
{
    var json = $$"""
               {
                 "password": "{{password}}",
                 "tags": ""
               }
               """;
    var content = new StringContent(json, Encoding.UTF8, "application/json");
    var response = await _httpClient.PutAsync($"/api/users/{username}", content);
    response.EnsureSuccessStatusCode();
}
```

В итоге RabbitMQ в системе выполняет роль надежного транспортного слоя, развязывая по времени передачу телеметрии и вычислительную обработку сигналов.

## 8.6 Взаимодействие с базой данных

Для работы с базой данных PostgreSQL используется `Entity Framework Core` с провайдером `Npgsql`. Центральным компонентом доступа к данным является класс `AppDbContext`, в котором описаны сущности, представления и дополнительные query-модели.

```csharp
public class AppDbContext : DbContext
{
    public DbSet<Microcontroller> Microcontrollers => Set<Microcontroller>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<MonitoringRegisters> MonitoringRegisters => Set<MonitoringRegisters>();
    public DbSet<PatternRegister> PatternRegisters => Set<PatternRegister>();
    public DbSet<EventLog> EventLogs => Set<EventLog>();
}
```

Часть сущностей отображается не на таблицы, а на представления базы данных. Это позволяет серверу получать уже подготовленные агрегированные данные для экранов мониторинга и отчетов.

```csharp
modelBuilder.Entity<EquipmentRegister>(e =>
{
    e.HasNoKey();
    e.ToView("equipment_registers", "power_signature");
});

modelBuilder.Entity<WaitingСontroller>(e =>
{
    e.HasNoKey();
    e.ToView("waiting_controllers", "power_signature");
});
```

Для простых выборок используются стандартные LINQ-запросы без отслеживания сущностей:

```csharp
public async Task<IReadOnlyList<MonitoringRegisters>> GetAllAsync(CancellationToken ct) => 
    await db.MonitoringRegisters.AsNoTracking().ToListAsync(ct);
```

Для операций, инкапсулированных в БД, используются вызовы SQL-функций. Например, сохранение результата анализа производственного цикла выполняется вызовом функции `save_production_cycle_result`.

```csharp
await db.Database.ExecuteSqlRawAsync(
    """
    select *
    from power_signature.save_production_cycle_result(
        p_process_id => {0}::uuid,
        p_device_uid => {1}::text,
        p_started_at => {2}::timestamptz,
        p_ended_at => {3}::timestamptz,
        p_predicted_class => {4}::text,
        p_is_unknown => {5}::boolean,
        p_confidence => {6}::real,
        p_raw_uri => {7}::text
    );
    """,
    [processId, deviceUid, startedAt, endedAt, predictedClass, isUnknown, confidence, rawUri],
    cancellationToken);
```

Регистрация зависимостей уровня хранения данных и внешних компонентов выполняется централизованно:

```csharp
services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(dataSource).UseSnakeCaseNamingConvention());

services.AddScoped<IMicrocontrollerRepository, DeviceRepository>();
services.AddScoped<IUserRepository, UserRepository>();
services.AddScoped<IMonitoringRegistersRepository, MonitoringRegistersRepository>();
services.AddScoped<IProductionCycleResultRepository, ProductionCycleResultRepository>();
```

Таким образом, взаимодействие с базой данных построено по смешанной модели: для стандартных CRUD-операций применяется ORM, а для сложных серверных операций и отчетных выборок используются представления и хранимые функции PostgreSQL.
