using Microsoft.Extensions.Configuration;
using PowerSignature.Infrastructure.RabbitMq;
using RabbitMQ.Client;

namespace PowerSignature.Tests.Infrastructure;

public sealed class RabbitMqFixture : IAsyncLifetime
{
    private RabbitMqOptions _options = new();

    public string AnalysisRequestQueue => "analysis.request";
    public string AnalysisResponseQueue => "analysis.response";

    public async Task InitializeAsync()
    {
        _options = BuildConfiguration().GetSection("RabbitMq").Get<RabbitMqOptions>()
                   ?? throw new InvalidOperationException(
                       "RabbitMq settings are not configured. Use PowerSignature.Core/appsettings.json or RabbitMq__* environment variables.");
        await Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await Task.CompletedTask;
    }

    public RabbitMqOptions CreateOptions()
    {
        return new RabbitMqOptions
        {
            HostName = _options.HostName,
            UserName = _options.UserName,
            Password = _options.Password,
            QueueName = _options.QueueName,
            AnalysisRequestQueue = AnalysisRequestQueue,
            AnalysisResponseQueue = AnalysisResponseQueue,
            ProcessTimeoutMs = _options.ProcessTimeoutMs,
            ProcessWindowCount = _options.ProcessWindowCount
        };
    }

    public Task<IConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = 5672,
            UserName = _options.UserName,
            Password = _options.Password
        };

        return factory.CreateConnectionAsync(cancellationToken);
    }

    private static IConfiguration BuildConfiguration()
    {
        return TestConfiguration.BuildFromCoreAppSettings();
    }
}
