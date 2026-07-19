using System.Runtime.CompilerServices;
using System.Text;

namespace PowerSignature.Tests.Infrastructure;

internal static class TestConsoleEncoding
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        try
        {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = Encoding.UTF8;
        }
        catch
        {
            // Ignore console encoding setup errors in runners that do not expose a real console.
        }
    }
}
