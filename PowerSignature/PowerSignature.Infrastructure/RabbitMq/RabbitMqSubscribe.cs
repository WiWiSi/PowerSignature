using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using StackExchange.Redis;

namespace PowerSignature.Infrastructure.RabbitMq;

public class RabbitMqSubscribe : BackgroundService //фоном запускать
{
    private static readonly TimeSpan TimeoutSweepInterval = TimeSpan.FromSeconds(1);
    private readonly RabbitMqOptions _options;
    private readonly IRabbitMqPublisher _rabbitMqPublisher;
    private readonly IProcessStateStore _processStateStore;
    private readonly IProcessAggregationStore _processAggregationStore;
    private readonly IMonitoringSignatureStream _monitoringSignatureStream;
    private readonly IActualSignatureStorage _actualSignatureStorage;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };
    private long _receivedCounter;

    public RabbitMqSubscribe(
        IOptions<RabbitMqOptions> options,
        IRabbitMqPublisher rabbitMqPublisher,
        IProcessStateStore processStateStore,
        IProcessAggregationStore processAggregationStore,
        IMonitoringSignatureStream monitoringSignatureStream,
        IActualSignatureStorage actualSignatureStorage,
        IServiceScopeFactory scopeFactory)
    {
        _options = options.Value;
        _rabbitMqPublisher = rabbitMqPublisher;
        _processStateStore = processStateStore;
        _processAggregationStore = processAggregationStore;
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

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var rawMessage = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
                var routingKey = eventArgs.RoutingKey;

                Console.WriteLine("====================================");

                var stmMessage = JsonSerializer.Deserialize<SignalWindowMessage>(rawMessage, _jsonOptions);

                if (stmMessage is null)
                {
                    Console.WriteLine("Failed to deserialize STM message.");
                    await channel.BasicAckAsync(eventArgs.DeliveryTag, false, stoppingToken);
                    return;
                }

                var deviceId = ExtractDeviceId(routingKey);
                var recvNo = Interlocked.Increment(ref _receivedCounter);
                if (recvNo <= 10 || recvNo % 100 == 0)
                {
                    Console.WriteLine(
                        $"[RABBIT] message received | routingKey={routingKey} | deviceId={deviceId} | values={stmMessage.Values.Count} | total={recvNo}");
                }
                var serverTs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var sampledAt = DateTimeOffset.UtcNow;

                await _monitoringSignatureStream.PublishWindowAsync(
                    deviceId,
                    stmMessage.Values,
                    sampledAt,
                    stoppingToken);

                var processState = await _processStateStore.GetAsync(deviceId, stoppingToken);

                if (processState is not null &&
                    await TryFinalizeTimedOutProcessAsync(processState, serverTs, stoppingToken))
                {
                    processState = null;
                }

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

                    Console.WriteLine($"Started new process: {processState.ProcessId} for device: {deviceId}");
                }

                var aggregation = await _processAggregationStore.GetAsync(processState.ProcessId, stoppingToken);
                if (aggregation is null)
                {
                    aggregation = new ProcessAggregationDto
                    {
                        ProcessId = processState.ProcessId,
                        DeviceId = deviceId
                    };
                }
                else if (!string.Equals(aggregation.DeviceId, deviceId, StringComparison.Ordinal))
                {
                    aggregation.DeviceId = deviceId;
                }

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

                processState.WindowIndex += 1;
                processState.LastUpdatedAt = serverTs;

                await _processStateStore.SetAsync(processState, stoppingToken);

                Console.WriteLine(
                    $"Updated process state | DeviceId={deviceId} | ProcessId={processState.ProcessId} | NextWindowIndex={processState.WindowIndex}");

                await channel.BasicAckAsync(eventArgs.DeliveryTag, false, stoppingToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error while processing STM message:");
                Console.WriteLine(ex);
                await channel.BasicAckAsync(eventArgs.DeliveryTag, false, stoppingToken);
            }
        };

        await channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken
        );

        await channel.BasicConsumeAsync(
            queue: _options.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken
        );

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SweepTimedOutProcessesAsync(stoppingToken);
            }
            catch (RedisConnectionException ex)
            {
                Console.WriteLine("Valkey is unavailable during timeout sweep:");
                Console.WriteLine(ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Unexpected error during timeout sweep:");
                Console.WriteLine(ex);
            }

            await Task.Delay(TimeoutSweepInterval, stoppingToken);
        }
    }

    private static string ExtractDeviceId(string routingKey)
    {
        var parts = routingKey.Split('.', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length >= 3 && parts[0] == "stm" && parts[^1] == "data")
        {
            return parts[1];
        }

        return "unknown-device";
    }

    internal static DateTimeOffset ResolveProcessEndedAt(DateTimeOffset startedAt, long lastUpdatedAt)
    {
        var endedAt = DateTimeOffset.FromUnixTimeMilliseconds(lastUpdatedAt);
        return endedAt > startedAt ? endedAt : startedAt.AddMilliseconds(1);
    }

    private async Task SweepTimedOutProcessesAsync(CancellationToken stoppingToken)
    {
        var states = await _processStateStore.GetAllAsync(stoppingToken);
        if (states.Count == 0)
        {
            return;
        }

        var serverTs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        foreach (var state in states)
        {
            await TryFinalizeTimedOutProcessAsync(state, serverTs, stoppingToken);
        }
    }

    private async Task<bool> TryFinalizeTimedOutProcessAsync(
        ProcessStateDto processState,
        long serverTs,
        CancellationToken stoppingToken)
    {
        var currentState = await _processStateStore.GetAsync(processState.DeviceId, stoppingToken);
        if (currentState is null || currentState.ProcessId != processState.ProcessId)
        {
            return false;
        }

        var idleTimeMs = serverTs - currentState.LastUpdatedAt;
        if (idleTimeMs <= _options.ProcessTimeoutMs)
        {
            return false;
        }

        Console.WriteLine(
            $"Process timeout detected | DeviceId={currentState.DeviceId} | " +
            $"OldProcessId={currentState.ProcessId} | IdleMs={idleTimeMs}");

        var timedOutAggregation = await _processAggregationStore.GetAsync(currentState.ProcessId, stoppingToken);
        if (timedOutAggregation is not null)
        {
            timedOutAggregation.DeviceId = currentState.DeviceId;
            var finalResult = BuildFinalResult(timedOutAggregation);
            var startedAtUtc = DateTimeOffset.FromUnixTimeMilliseconds(currentState.StartedAt);
            var endedAtUtc = ResolveProcessEndedAt(startedAtUtc, currentState.LastUpdatedAt);

            Console.WriteLine("====================================");
            Console.WriteLine("FINAL PROCESS RESULT:");
            Console.WriteLine(JsonSerializer.Serialize(finalResult, _jsonOptions));

            var rawUri = await _actualSignatureStorage.SaveFinalResultAsync(
                timedOutAggregation.DeviceId,
                timedOutAggregation.ProcessId,
                finalResult,
                timedOutAggregation,
                stoppingToken);
            await using var scope = _scopeFactory.CreateAsyncScope();
            var productionCycleResultRepository = scope.ServiceProvider
                .GetRequiredService<IProductionCycleResultRepository>();

            await productionCycleResultRepository.SaveProductionCycleResultAsync(
                processId: timedOutAggregation.ProcessId,
                deviceUid: timedOutAggregation.DeviceId,
                startedAt: startedAtUtc,
                endedAt: endedAtUtc,
                predictedClass: finalResult.PredictedClass,
                isUnknown: finalResult.IsUnknown,
                confidence: finalResult.Confidence,
                rawUri: rawUri,
                cancellationToken: stoppingToken);

            await _processAggregationStore.RemoveAsync(currentState.ProcessId, stoppingToken);
        }
        else
        {
            Console.WriteLine($"No aggregation found for ProcessId={currentState.ProcessId}");
        }

        await _processStateStore.RemoveAsync(currentState.DeviceId, stoppingToken);
        return true;
    }

    private static FinalProcessResultDto BuildFinalResult(ProcessAggregationDto aggregation)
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
