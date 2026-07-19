using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.RabbitMq;
using PowerSignature.Tests.Infrastructure;
using RabbitMQ.Client;

namespace PowerSignature.Tests;

public sealed class RabbitMqIntegrationTests : IClassFixture<RabbitMqFixture>
{
    private readonly RabbitMqFixture _fixture;

    public RabbitMqIntegrationTests(RabbitMqFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task RabbitMq_WhenAnalysisRequestPublished_MessageAppearsInQueue()
    {
        Console.WriteLine("[TEST] Integration check RabbitMQ: publishing analysis request.");
        await using var publisher = new RabbitMqPublisher(Options.Create(_fixture.CreateOptions()));
        await using var connection = await _fixture.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.QueueDeclareAsync(_fixture.AnalysisRequestQueue, true, false, false);

        var message = new AnalysisRequestMessage
        {
            RequestId = Guid.NewGuid(),
            ProcessId = Guid.NewGuid(),
            WindowIndex = 3,
            DeviceId = "device-01",
            SourceRoutingKey = "stm.device-01.data",
            DeviceTsStart = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ServerTs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            SampleRateHz = 3200,
            Count = 4,
            Rms = 0.42,
            Values = [0.11, 0.22, 0.33, 0.44]
        };

        await publisher.PublishAnalysisRequestAsync(message);
        var result = await channel.BasicGetAsync(_fixture.AnalysisRequestQueue, true);

        Assert.NotNull(result);
        var json = Encoding.UTF8.GetString(result!.Body.ToArray());
        using var payload = JsonDocument.Parse(json);
        Assert.Equal(message.RequestId, payload.RootElement.GetProperty("requestId").GetGuid());
        Assert.Equal(message.ProcessId, payload.RootElement.GetProperty("processId").GetGuid());
        Assert.Equal(message.WindowIndex, payload.RootElement.GetProperty("windowIndex").GetInt32());
        Assert.Equal(message.DeviceId, payload.RootElement.GetProperty("deviceId").GetString());
        Assert.Equal(message.SampleRateHz, payload.RootElement.GetProperty("sampleRateHz").GetInt32());
        Assert.Equal(message.Count, payload.RootElement.GetProperty("count").GetInt32());
        Assert.Equal(message.Values.Count, payload.RootElement.GetProperty("values").GetArrayLength());
    }

    [Fact]
    public async Task RabbitMq_WhenAnalysisResponseReceived_DoesNotPersistByWindowCount()
    {
        var options = _fixture.CreateOptions();
        options.ProcessWindowCount = 2;

        var aggregationStore = new InMemoryProcessAggregationStore();
        var stateStore = new InMemoryProcessStateStore();
        var monitoringStream = new Mock<IMonitoringSignatureStream>();
        var actualSignatureStorage = new Mock<IActualSignatureStorage>(MockBehavior.Strict);
        var repository = new Mock<IProductionCycleResultRepository>(MockBehavior.Strict);

        var processId = Guid.NewGuid();
        var deviceId = "A1B2C3D4";

        await aggregationStore.SetAsync(new ProcessAggregationDto
        {
            ProcessId = processId,
            DeviceId = deviceId,
            TotalWindows = 1,
            ClassWins = new Dictionary<string, int> { ["cycle-A"] = 1 },
            ClassSimilaritySums = new Dictionary<string, double> { ["cycle-A"] = 0.85 }
        });

        await stateStore.SetAsync(new ProcessStateDto
        {
            DeviceId = deviceId,
            ProcessId = processId,
            WindowIndex = 1,
            StartedAt = DateTimeOffset.UtcNow.AddSeconds(-5).ToUnixTimeMilliseconds(),
            LastUpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        });

        await using var provider = new ServiceCollection()
            .AddSingleton(repository.Object)
            .AddSingleton<IProductionCycleResultRepository>(repository.Object)
            .BuildServiceProvider();

        var subscriber = new RabbitMqAnalysisResponseSubscribe(
            Options.Create(options),
            aggregationStore,
            stateStore,
            monitoringStream.Object,
            actualSignatureStorage.Object,
            provider.GetRequiredService<IServiceScopeFactory>());

        try
        {
            await subscriber.StartAsync(CancellationToken.None);
            await Task.Delay(500);

            await using var connection = await _fixture.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();
            await channel.QueueDeclareAsync(_fixture.AnalysisResponseQueue, true, false, false);

            var responseMessage = new PythonAnalysisResponseMessage
            {
                RequestId = Guid.NewGuid(),
                ProcessId = processId,
                WindowIndex = 1,
                PredictedClass = "cycle-A",
                IsUnknown = false,
                Similarity = 0.91,
                DtwDistance = 0.12,
                Method = "dtw"
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responseMessage));

            await channel.BasicPublishAsync(string.Empty, _fixture.AnalysisResponseQueue, false, body);
            await Task.Delay(1000);

            var updatedAggregation = await aggregationStore.GetAsync(processId, CancellationToken.None);
            var updatedState = await stateStore.GetAsync(deviceId, CancellationToken.None);

            Assert.NotNull(updatedAggregation);
            Assert.Equal(2, updatedAggregation!.TotalWindows);
            Assert.Equal(2, updatedAggregation.ClassWins["cycle-A"]);
            Assert.NotNull(updatedState);
            Assert.Equal(processId, updatedState!.ProcessId);

            actualSignatureStorage.Verify(
                x => x.SaveFinalResultAsync(
                    It.IsAny<string>(),
                    It.IsAny<Guid>(),
                    It.IsAny<object>(),
                    It.IsAny<object>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);

            repository.Verify(
                x => x.SaveProductionCycleResultAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<string>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<string>(),
                    It.IsAny<bool>(),
                    It.IsAny<double>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);

            monitoringStream.Verify(
                x => x.UpdateLeaderAsync(deviceId, "cycle-A", It.IsAny<double>(), It.IsAny<CancellationToken>()),
                Times.AtLeastOnce);
        }
        finally
        {
            await subscriber.StopAsync(CancellationToken.None);
            subscriber.Dispose();
        }
    }
}
