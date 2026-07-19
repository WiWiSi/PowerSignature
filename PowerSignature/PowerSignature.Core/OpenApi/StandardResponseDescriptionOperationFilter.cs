using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PowerSignature.Core.OpenApi;

public sealed class StandardResponseDescriptionOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        foreach (var response in operation.Responses)
        {
            if (StandardResponseDescriptions.TryGetDescription(response.Key, out var description))
            {
                response.Value.Description = description;
            }
        }
    }
}
