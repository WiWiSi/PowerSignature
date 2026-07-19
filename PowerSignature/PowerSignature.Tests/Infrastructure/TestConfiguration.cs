using Microsoft.Extensions.Configuration;

namespace PowerSignature.Tests.Infrastructure;

internal static class TestConfiguration
{
    public static IConfiguration BuildFromCoreAppSettings()
    {
        var coreProjectPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "PowerSignature.Core"));

        return new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(coreProjectPath, "appsettings.json"), optional: false)
            .AddJsonFile(Path.Combine(coreProjectPath, "appsettings.Development.json"), optional: true)
            .AddEnvironmentVariables()
            .Build();
    }
}
