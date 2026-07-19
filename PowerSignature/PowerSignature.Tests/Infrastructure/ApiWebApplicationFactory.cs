using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;

namespace PowerSignature.Tests.Infrastructure;

public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            var coreProjectPath = Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "PowerSignature.Core"));

            configBuilder.AddJsonFile(Path.Combine(coreProjectPath, "appsettings.json"), optional: false);
            configBuilder.AddJsonFile(Path.Combine(coreProjectPath, "appsettings.Development.json"), optional: true);
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IUserRepository>();
            services.RemoveAll<IUserRegisterRepository>();
            services.RemoveAll<IListWorkshopSectionRepository>();
            services.RemoveAll<IEquipmentRegisterRepository>();
            services.RemoveAll<IMonitoringRegistersRepository>();
            services.RemoveAll<IEventLogRepository>();
            services.RemoveAll<IEnterpriseAnalyticsRepository>();
            services.RemoveAll<IPasswordHasher>();

            services.AddSingleton<ApiUserRepository>();
            services.AddSingleton<IUserRepository>(sp => sp.GetRequiredService<ApiUserRepository>());
            services.AddSingleton<IUserRegisterRepository, ApiUserRegisterRepository>();
            services.AddSingleton<IListWorkshopSectionRepository, ApiListWorkshopSectionRepository>();
            services.AddSingleton<IEquipmentRegisterRepository, ApiEquipmentRegisterRepository>();
            services.AddSingleton<IMonitoringRegistersRepository, ApiMonitoringRegistersRepository>();
            services.AddSingleton<IEventLogRepository, ApiEventLogRepository>();
            services.AddSingleton<IEnterpriseAnalyticsRepository, ApiEnterpriseAnalyticsRepository>();
            services.AddSingleton<IPasswordHasher, PlainTextPasswordHasher>();
            services.Configure<HostOptions>(options =>
            {
                options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore;
            });
        });
    }

    public async Task<HttpClient> CreateAuthorizedClientAsync(ApiUserKind userKind)
    {
        var client = CreateClient();
        var password = userKind == ApiUserKind.Admin ? ApiTestData.AdminPassword : ApiTestData.OperatorPassword;
        var login = userKind == ApiUserKind.Admin ? "admin" : "operator";

        var response = await client.PostAsJsonAsync("/auth/login", new LoginRequest(login, password));
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = payload.GetProperty("accessToken").GetString()
                    ?? throw new InvalidOperationException("JWT token was not returned by login endpoint.");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

public enum ApiUserKind
{
    Admin,
    Operator
}

internal sealed class PlainTextPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => password;

    public bool Verify(string password, string passwordHash) => password == passwordHash;
}

internal sealed class ApiUserRepository : IUserRepository
{
    private readonly List<User> _users = [ApiTestData.AdminUser, ApiTestData.OperatorUser];
    private readonly List<UserSession> _sessions = [];

    public Task<User?> FindByLoginWithRoleAsync(string login, CancellationToken ct)
        => Task.FromResult(_users.SingleOrDefault(x => string.Equals(x.Login, login, StringComparison.OrdinalIgnoreCase)));

    public Task<User?> GetByIdWithRoleAsync(Guid id, CancellationToken ct)
        => Task.FromResult(_users.SingleOrDefault(x => x.Id == id));

    public Task AddUserSessionAsync(UserSession session, CancellationToken ct)
    {
        _sessions.Add(session);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;

    public Task TouchLastActivityAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var user = _users.SingleOrDefault(x => x.Id == userId);
        if (user is not null)
        {
            user.LastActivityAt = now;
        }

        return Task.CompletedTask;
    }

    public Task<UserSession?> FindUserSessionByRefreshTokenHashAsync(string tokenHash, CancellationToken ct)
        => Task.FromResult(_sessions.SingleOrDefault(x => x.RefreshTokenHash == tokenHash));

    public Task<UserSession?> FindActiveUserSessionByRefreshTokenHashAsync(string tokenHash, DateTimeOffset now, CancellationToken ct)
        => Task.FromResult(_sessions.SingleOrDefault(x =>
            x.RefreshTokenHash == tokenHash &&
            x.RevokedAt is null &&
            x.ExpiresAt > now));

    public Task DeleteUserAsync(Guid userId, CancellationToken ct) => Task.CompletedTask;

    public Task<bool> SetIsActiveAsync(Guid userId, bool isActive, CancellationToken ct)
    {
        var user = _users.SingleOrDefault(x => x.Id == userId);
        if (user is null)
        {
            return Task.FromResult(false);
        }

        user.IsActive = isActive;

        if (!isActive)
        {
            var revokedAt = DateTimeOffset.UtcNow;
            foreach (var session in _sessions.Where(x => x.UserId == userId && x.RevokedAt is null))
            {
                session.RevokedAt = revokedAt;
                session.RevokeReason = "user_banned";
            }
        }

        return Task.FromResult(true);
    }
}

internal sealed class ApiUserRegisterRepository : IUserRegisterRepository
{
    public Task<IReadOnlyList<UserRegister>> GetAllAsync(CancellationToken ct)
    {
        IReadOnlyList<UserRegister> users =
        [
            new UserRegister
            {
                Id = ApiTestData.AdminUserId,
                LastName = "Ivanov",
                FirstName = "Ivan",
                Surname = "Ivanovich",
                Code = "admin",
                RoleName = "Administrator",
                WorkshopSection = ["Assembly / Line 1"]
            }
        ];

        return Task.FromResult(users);
    }
}

internal sealed class ApiListWorkshopSectionRepository : IListWorkshopSectionRepository
{
    public Task<IReadOnlyList<ListWorkshopSection>> GetAllAsync(CancellationToken ct)
    {
        IReadOnlyList<ListWorkshopSection> items =
        [
            new()
            {
                Workshop = "Workshop A",
                Sections = ["Line 1", "Line 2"]
            }
        ];

        return Task.FromResult(items);
    }
}

internal sealed class ApiEquipmentRegisterRepository : IEquipmentRegisterRepository
{
    public Task<IReadOnlyList<EquipmentRegister>> GetAllAsync(CancellationToken ct)
    {
        IReadOnlyList<EquipmentRegister> items =
        [
            new()
            {
                BindingId = Guid.NewGuid(),
                MachineId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                MachineName = "Press #1",
                WorkshopName = "Workshop A",
                NameSection = "Line 1",
                TypeName = "Press",
                StatusName = "Running",
                MicroId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                MicroName = "STM-01",
                MicroIp = "192.168.1.20",
                EndAt = DateTimeOffset.UtcNow
            }
        ];

        return Task.FromResult(items);
    }
}

internal sealed class ApiMonitoringRegistersRepository : IMonitoringRegistersRepository
{
    public Task<IReadOnlyList<MonitoringRegisters>> GetAllAsync(CancellationToken ct)
    {
        IReadOnlyList<MonitoringRegisters> items =
        [
            new()
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
                MachineName = "Press #1",
                WorkshopName = "Workshop A",
                NameSection = "Line 1",
                StatusName = "Running",
                TypeName = "Press",
                EndAt = DateTimeOffset.UtcNow,
                MicroName = "STM-01",
                MicroIp = "192.168.1.20",
                Uid = System.Text.Encoding.ASCII.GetBytes("A1B2C3D4")
            }
        ];

        return Task.FromResult(items);
    }
}

internal sealed class ApiEventLogRepository : IEventLogRepository
{
    public Task<IReadOnlyList<EventLog>> GetEventLogAsync(DateTimeOffset dateFrom, DateTimeOffset dateTo, CancellationToken ct)
    {
        IReadOnlyList<EventLog> items =
        [
            new()
            {
                EventId = "evt-01",
                EventTime = DateTimeOffset.UtcNow.AddMinutes(-30),
                TimeText = "30 minutes ago",
                MachineId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                MachineName = "Press #1",
                InventoryNumber = "INV-001",
                WorkshopName = "Workshop A",
                NameSection = "Line 1",
                TypeName = "Press",
                EventType = "status",
                EventName = "Cycle completed",
                Status = "Completed",
                DurationSec = 42,
                DurationText = "42 sec",
                Comment = "Completed successfully",
                Level = "info",
                SourceType = "analysis",
                SourceId = "source-01"
            }
        ];

        return Task.FromResult(items);
    }
}

internal sealed class ApiEnterpriseAnalyticsRepository : IEnterpriseAnalyticsRepository
{
    public Task<string> GetEnterpriseAnalyticsAsync(
        DateTimeOffset dateFrom,
        DateTimeOffset dateTo,
        Guid? workshopId,
        short? machineTypeId,
        CancellationToken ct)
    {
        return Task.FromResult(
            """
            {
              "utilization": 0.82,
              "downtime": 0.11,
              "cycleCount": 124,
              "unknownCycles": 3,
              "confidence": 0.94
            }
            """);
    }
}
