using Microsoft.Extensions.Configuration;
using PowerSignature.Infrastructure.Valkey;
using StackExchange.Redis;

namespace PowerSignature.Tests.Infrastructure;

public sealed class ValkeyFixture : IAsyncLifetime
{
    public IConnectionMultiplexer Connection { get; private set; } = null!;

    public ValkeyOptions Options { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Options = BuildConfiguration().GetSection("Valkey").Get<ValkeyOptions>()
                  ?? throw new InvalidOperationException(
                      "Valkey settings are not configured. Use PowerSignature.Core/appsettings.json or Valkey__* environment variables.");

        var configuration = new ConfigurationOptions
        {
            AbortOnConnectFail = false,
            DefaultDatabase = Options.DefaultDatabase
        };
        configuration.EndPoints.Add(Options.Host, Options.Port);
        if (!string.IsNullOrWhiteSpace(Options.Password))
        {
            configuration.Password = Options.Password;
        }

        Connection = await ConnectionMultiplexer.ConnectAsync(configuration);
    }

    public async Task DisposeAsync()
    {
        Connection.Dispose();
        await Task.CompletedTask;
    }

    private static IConfiguration BuildConfiguration()
    {
        return TestConfiguration.BuildFromCoreAppSettings();
    }
}
