using System.Text.Json.Nodes;

namespace PowerSignature.Core.OpenApi;

public static class SwaggerExampleFactory
{
    public static JsonObject Error(string message)
    {
        return new JsonObject
        {
            ["success"] = false,
            ["message"] = message
        };
    }
}
