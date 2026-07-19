using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PowerSignature.Infrastructure.RabbitMq;

public sealed class RabbitMqAnalysisResponseSubscribe: BackgroundService
{
    private const string WorkStatusName = "В работе";
    private readonly RabbitMqOptions _options;
    private readonly IProcessAggregationStore _processAggregationStore;
    private readonly IProcessStateStore _processStateStore;
    private readonly IMonitoringSignatureStream _monitoringSignatureStream;
    private readonly IActualSignatureStorage _actualSignatureStorage;
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public RabbitMqAnalysisResponseSubscribe(
        IOptions<RabbitMqOptions> options,
        IProcessAggregationStore processAggregationStore,
        IProcessStateStore processStateStore,
        IMonitoringSignatureStream monitoringSignatureStream,
        IActualSignatureStorage actualSignatureStorage,
        IServiceScopeFactory scopeFactory)
    {
        _options = options.Value;
        _processAggregationStore = processAggregationStore;
        _processStateStore = processStateStore;
        _monitoringSignatureStream = monitoringSignatureStream;
        _actualSignatureStorage = actualSignatureStorage;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            UserName = _options.UserName,
            Password = _options.Password
        };

        var connection = await factory.CreateConnectionAsync(stoppingToken);
        var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: _options.AnalysisResponseQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken
        );

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var rawMessage = Encoding.UTF8.GetString(eventArgs.Body.ToArray());

                Console.WriteLine("====================================");
                Console.WriteLine("Raw Python response:");
                Console.WriteLine(rawMessage);

                var response = JsonSerializer.Deserialize<PythonAnalysisResponseMessage>(rawMessage, _jsonOptions);

                if (response is null)
                {
                    Console.WriteLine("Failed to deserialize Python response.");
                    await channel.BasicAckAsync(eventArgs.DeliveryTag, false, stoppingToken);
                    return;
                }

                Console.WriteLine(
                    $"CURRENT WINDOW RESULT | ProcessId={response.ProcessId} | " +
                    $"WindowIndex={response.WindowIndex} | " +
                    $"Class={response.PredictedClass} | " +
                    $"Similarity={response.Similarity:F4} | " +
                    $"Unknown={response.IsUnknown}");

                var aggregation = await _processAggregationStore.GetAsync(response.ProcessId, stoppingToken);

                if (aggregation is null)
                {
                    aggregation = new ProcessAggregationDto
                    {
                        ProcessId = response.ProcessId,
                        DeviceId = "unknown-device"
                    };
                }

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

                await _processAggregationStore.SetAsync(aggregation, stoppingToken);

                await PromoteWorkStatusAsync(aggregation, response.ProcessId, stoppingToken);

                var currentLeader = BuildCurrentLeader(aggregation);
                if (!string.IsNullOrWhiteSpace(aggregation.DeviceId) &&
                    !string.Equals(aggregation.DeviceId, "unknown-device", StringComparison.OrdinalIgnoreCase))
                {
                    await _monitoringSignatureStream.UpdateLeaderAsync(
                        aggregation.DeviceId,
                        currentLeader.PredictedClass,
                        currentLeader.Confidence,
                        stoppingToken);
                }

                Console.WriteLine(
                    $"CURRENT PROCESS LEADER | ProcessId={aggregation.ProcessId} | " +
                    $"Leader={currentLeader.PredictedClass} | " +
                    $"Confidence={currentLeader.Confidence:F4} | " +
                    $"UnknownProbability={currentLeader.UnknownProbability:F4} | " +
                    $"UnknownWindows={aggregation.UnknownWindows}/{aggregation.TotalWindows}");

                await channel.BasicAckAsync(eventArgs.DeliveryTag, false, stoppingToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error while processing Python response:");
                Console.WriteLine(ex);

                await channel.BasicAckAsync(eventArgs.DeliveryTag, false, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: _options.AnalysisResponseQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken
        );

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task PromoteWorkStatusAsync(
        ProcessAggregationDto aggregation,
        Guid processId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(aggregation.DeviceId) ||
            string.Equals(aggregation.DeviceId, "unknown-device", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var processState = await _processStateStore.GetAsync(aggregation.DeviceId, cancellationToken);
        if (processState is null || processState.ProcessId != processId)
        {
            return;
        }

        var startedAt = DateTimeOffset.FromUnixTimeMilliseconds(processState.StartedAt);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var machineStatusSyncRepository = scope.ServiceProvider.GetRequiredService<IMachineStatusSyncRepository>();
        await machineStatusSyncRepository.SetCurrentStatusByDeviceAsync(
            aggregation.DeviceId,
            WorkStatusName,
            startedAt,
            cancellationToken);
        await _monitoringSignatureStream.PublishStatusAsync(
            aggregation.DeviceId,
            WorkStatusName,
            startedAt,
            cancellationToken);
    }

    private static FinalProcessResultDto BuildCurrentLeader(ProcessAggregationDto aggregation)
    {
        if (aggregation.TotalWindows <= 0)
        {
            return new FinalProcessResultDto
            {
                ProcessId = aggregation.ProcessId,
                DeviceId = aggregation.DeviceId,
                PredictedClass = "unknown",
                IsUnknown = true,
                Confidence = 1.0,
                UnknownProbability = 1.0,
                TotalWindows = aggregation.TotalWindows,
                UnknownWindows = aggregation.UnknownWindows
            };
        }

        var totalWindows = aggregation.TotalWindows;
        var classScores = aggregation.ClassWins
            .Where(x => x.Value > 0 && aggregation.ClassSimilaritySums.ContainsKey(x.Key))
            .ToDictionary(
                x => x.Key,
                x =>
                {
                    var winsShare = (double)x.Value / totalWindows;
                    var avgSimilarity = aggregation.ClassSimilaritySums[x.Key] / x.Value;
                    return winsShare * avgSimilarity;
                });

        var unknownScore = (double)aggregation.UnknownWindows / totalWindows;
        var scoresSum = unknownScore + classScores.Values.Sum();

        if (scoresSum <= 0.0 || classScores.Count == 0)
        {
            return new FinalProcessResultDto
            {
                ProcessId = aggregation.ProcessId,
                DeviceId = aggregation.DeviceId,
                PredictedClass = "unknown",
                IsUnknown = true,
                Confidence = 1.0,
                UnknownProbability = 1.0,
                TotalWindows = aggregation.TotalWindows,
                UnknownWindows = aggregation.UnknownWindows
            };
        }

        var leader = classScores.MaxBy(x => x.Value);
        var unknownProbability = unknownScore / scoresSum;
        var leaderProbability = leader.Value / scoresSum;
        var isUnknown = unknownProbability >= leaderProbability;

        return new FinalProcessResultDto
        {
            ProcessId = aggregation.ProcessId,
            DeviceId = aggregation.DeviceId,
            PredictedClass = isUnknown ? "unknown" : leader.Key,
            IsUnknown = isUnknown,
            Confidence = isUnknown ? unknownProbability : leaderProbability,
            UnknownProbability = unknownProbability,
            TotalWindows = aggregation.TotalWindows,
            UnknownWindows = aggregation.UnknownWindows
        };
    }
}
