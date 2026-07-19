using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;

using RabbitMQ.Client;

namespace PowerSignature.Infrastructure.RabbitMq;

public sealed class RabbitMqPublisher: IRabbitMqPublisher, IAsyncDisposable
{
    private const string PatternsUpdateMessageType = "patterns_update";
    private readonly RabbitMqOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ConnectionFactory _factory;

    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqPublisher(IOptions<RabbitMqOptions> options)
    {
        _options = options.Value;

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        _factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            UserName = _options.UserName,
            Password = _options.Password
        };
    }
    public async Task PublishAnalysisRequestAsync(
        AnalysisRequestMessage message,
        CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken);

        var payload = JsonSerializer.Serialize(message, _jsonOptions);
        var body = Encoding.UTF8.GetBytes(payload);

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

        Console.WriteLine("Published analysis request to RabbitMQ:");
        Console.WriteLine(payload);
    }

    public async Task PublishPatternsUpdateAsync(CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken);

        var payload = JsonSerializer.Serialize(new
        {
            type = PatternsUpdateMessageType
        }, _jsonOptions);
        var body = Encoding.UTF8.GetBytes(payload);

        await _channel!.QueueDeclareAsync(
            queue: _options.PatternsUpdateQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken
        );

        await _channel.BasicPublishAsync(
            exchange: "",
            routingKey: _options.PatternsUpdateQueue,
            mandatory: false,
            body: body,
            cancellationToken: cancellationToken
        );

        Console.WriteLine("Published patterns update to RabbitMQ:");
        Console.WriteLine(payload);
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (_connection is { IsOpen: true } && _channel is { IsOpen: true })
            return;

        _connection ??= await _factory.CreateConnectionAsync(cancellationToken);
        _channel ??= await _connection.CreateChannelAsync(cancellationToken: cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
            await _channel.DisposeAsync();

        if (_connection is not null)
            await _connection.DisposeAsync();
    }
}
