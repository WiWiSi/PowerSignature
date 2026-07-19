using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Infrastructure.Valkey;
using PowerSignature.Tests.Infrastructure;

namespace PowerSignature.Tests;

public sealed class ValkeyIntegrationTests : IClassFixture<ValkeyFixture>
{
    private readonly ValkeyFixture _fixture;

    public ValkeyIntegrationTests(ValkeyFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Valkey_StateStore_WritesCurrentState()
    {
        // Arrange
        Console.WriteLine("[TEST] Интеграционная проверка Valkey: запись текущего состояния.");
        Console.WriteLine("[TEST] Ожидание: ключ process-state:device-01 будет записан.");
        var store = new ValkeyProcessStateStore(Options.Create(_fixture.Options), _fixture.Connection);
        var state = new ProcessStateDto
        {
            DeviceId = "device-01",
            ProcessId = Guid.NewGuid(),
            WindowIndex = 4,
            StartedAt = 100,
            LastUpdatedAt = 200
        };

        // Act
        await store.SetAsync(state);
        var raw = await _fixture.Connection.GetDatabase().StringGetAsync("process-state:device-01");

        // Assert
        Assert.True(raw.HasValue);
        Assert.Contains("\"deviceId\":\"device-01\"", raw.ToString());
        Console.WriteLine("[TEST] Результат: состояние записано в Valkey.");
    }

    [Fact]
    public async Task Valkey_StateStore_ReadsCurrentState()
    {
        // Arrange
        Console.WriteLine("[TEST] Интеграционная проверка Valkey: чтение текущего состояния.");
        Console.WriteLine("[TEST] Ожидание: сохраненное состояние будет прочитано без искажений.");
        var store = new ValkeyProcessStateStore(Options.Create(_fixture.Options), _fixture.Connection);
        await _fixture.Connection.GetDatabase().StringSetAsync(
            "process-state:device-02",
            "{\"deviceId\":\"device-02\",\"processId\":\"11111111-1111-1111-1111-111111111111\",\"windowIndex\":7,\"startedAt\":1000,\"lastUpdatedAt\":2000}");

        // Act
        var result = await store.GetAsync("device-02");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("device-02", result!.DeviceId);
        Assert.Equal(7, result.WindowIndex);
        Console.WriteLine($"[TEST] Результат: прочитано состояние для {result.DeviceId} с windowIndex={result.WindowIndex}.");
    }

    [Fact]
    public async Task Valkey_StateKey_ExpiresAfterTtl()
    {
        // Arrange
        Console.WriteLine("[TEST] Интеграционная проверка Valkey: истечение TTL.");
        Console.WriteLine("[TEST] Ожидание: временный ключ будет удален после TTL.");
        var db = _fixture.Connection.GetDatabase();

        // Act
        await db.StringSetAsync("ttl-test-key", "value", TimeSpan.FromSeconds(1));
        await Task.Delay(1500);
        var exists = await db.KeyExistsAsync("ttl-test-key");

        // Assert
        Assert.False(exists);
        Console.WriteLine("[TEST] Результат: ключ удален после истечения TTL.");
    }
}
