using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using PowerSignature.Application.Interfaces;

namespace PowerSignature.Infrastructure.RabbitMq;

public class RabbitMqManagementService : IRabbitMqManagementService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public RabbitMqManagementService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;

        var byteArray = Encoding.ASCII.GetBytes(
            $"{_configuration["RabbitMq:AdminUser"]}:{_configuration["RabbitMq:AdminPassword"]}");

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));
    }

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

    public async Task SetPermissions(string username, string topic)
    {
        var json = $$"""
                     {
                       "configure": ".*",
                       "write": ".*",
                       "read": ".*"
                     }
                     """;
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _httpClient.PutAsync($"/api/permissions/%2F/{username}", content);
        response.EnsureSuccessStatusCode();
    }

    public async Task SetTopicPermissions(string username, string exchange)
    {
        var json = $$"""
                     {
                       "exchange": "{{exchange}}",
                       "write": ".*",
                       "read": ".*"
                     }
                     """;

        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _httpClient.PutAsync($"/api/topic-permissions/%2F/{username}", content);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyCollection<string>> GetConnectedUsernamesAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync("/api/connections", cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var usernames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in document.RootElement.EnumerateArray())
        {
            if (!item.TryGetProperty("user", out var userProperty) ||
                userProperty.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            if (item.TryGetProperty("state", out var stateProperty) &&
                stateProperty.ValueKind == JsonValueKind.String &&
                !string.Equals(stateProperty.GetString(), "running", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var username = userProperty.GetString();
            if (!string.IsNullOrWhiteSpace(username))
            {
                usernames.Add(username.Trim());
            }
        }

        return usernames.ToArray();
    }
}
