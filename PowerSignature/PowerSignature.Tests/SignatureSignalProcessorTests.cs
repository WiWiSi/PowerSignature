using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Services;

namespace PowerSignature.Tests;

public sealed class SignatureSignalProcessorTests
{
    [Fact]
    public void ComputePeakEnvelopeStatistics_WithSingleSpike_KeepsPeakRobust()
    {
        var phase = Enumerable.Range(0, 512)
            .Select(index => 2.0 * Math.PI * index / 512.0)
            .ToArray();
        var current = phase.Select(value => 9.0 * Math.Sin(value)).ToArray();
        current[17] = 30.0;
        var rectified = current.Select(Math.Abs).ToArray();

        var result = SignatureSignalProcessor.ComputePeakEnvelopeStatistics(
            rectified,
            new SignatureProcessingOptions());

        Assert.Equal(30.0, result.EnvelopeMax, 1);
        Assert.True(result.EnvelopePeak < 12.0);
        Assert.True(result.EnvelopePeak <= result.EnvelopeMax);
    }
}
