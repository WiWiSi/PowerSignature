using PowerSignature.Application.Services;

namespace PowerSignature.Tests;

public sealed class AddPatternServiceTests
{
    [Fact]
    public void BuildPattern_WhenSavingReference_PreservesSourceMetadata()
    {
        // Arrange
        const string sourceJson = """
                                  {
                                    "aggregation": {
                                      "sampleRateHz": 3200,
                                      "count": 3,
                                      "virtualGround": 1.65,
                                      "windows": [
                                        [1.0, 2.0, 3.0]
                                      ]
                                    }
                                  }
                                  """;

        // Act
        var result = AddPatternService.BuildPattern(sourceJson, "part_a", "pattern_1");

        // Assert
        Assert.Equal(3200, result.SampleRateHz);
        Assert.Equal("V", result.InputUnit);
        Assert.Equal("V", result.Unit);
        Assert.Equal(2000.0, result.CtRatio);
        Assert.Equal(33.0, result.BurdenOhm);
        Assert.Equal(3.3, result.AdcReferenceV);
        Assert.Equal(12, result.AdcResolutionBits);
        Assert.Equal("current-peak-envelope-v1", result.PreprocessingVersion);
    }

    [Fact]
    public void BuildPattern_WhenLegacyJsonHasUnitWithoutInputUnit_UsesUnitAsInputUnit()
    {
        const string sourceJson = """
                                  {
                                    "aggregation": {
                                      "sampleRateHz": 3200,
                                      "count": 3,
                                      "windows": [
                                        [0.1, -0.1, 0.1]
                                      ]
                                    },
                                    "processing": {
                                      "unit": "A"
                                    }
                                  }
                                  """;

        var result = AddPatternService.BuildPattern(sourceJson, "part_a", "pattern_legacy");

        Assert.Equal("A", result.InputUnit);
        Assert.Equal("A", result.Unit);
    }
}
