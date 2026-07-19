using System.Net;
using PowerSignature.Tests.Infrastructure;

namespace PowerSignature.Tests;

public sealed class AccessControlTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory _factory;

    public AccessControlTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutJwt_ReturnsUnauthorized()
    {
        // Arrange
        Console.WriteLine("[TEST] Проверка доступа к защищенному endpoint без JWT.");
        Console.WriteLine("[TEST] Ожидание: API вернет 401 Unauthorized.");
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/monitoring-register");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Console.WriteLine($"[TEST] Результат: получен HTTP {(int)response.StatusCode} {response.StatusCode}.");
    }

    [Fact]
    public async Task AdminEndpoint_WithNonAdminRole_ReturnsForbidden()
    {
        // Arrange
        Console.WriteLine("[TEST] Проверка доступа оператора к admin endpoint.");
        Console.WriteLine("[TEST] Ожидание: API вернет 403 Forbidden.");
        var client = await _factory.CreateAuthorizedClientAsync(ApiUserKind.Operator);

        // Act
        var response = await client.GetAsync("/api/user-register");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Console.WriteLine($"[TEST] Результат: получен HTTP {(int)response.StatusCode} {response.StatusCode}.");
    }
}
