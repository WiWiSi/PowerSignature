using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PowerSignature.Core.OpenApi;

public sealed class AuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var endpointMetadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        var hasAllowAnonymous = endpointMetadata.OfType<IAllowAnonymous>().Any();
        var authorizeAttributes = endpointMetadata.OfType<IAuthorizeData>().ToArray();

        if (hasAllowAnonymous || authorizeAttributes.Length == 0)
        {
            return;
        }

        operation.Security ??= new List<OpenApiSecurityRequirement>();

        var securityScheme = new OpenApiSecuritySchemeReference("Bearer", hostDocument: null!, externalResource: null!);

        operation.Security.Add(new OpenApiSecurityRequirement
        {
            { securityScheme, new List<string>() }
        });

        if (!operation.Responses.ContainsKey("401"))
        {
            operation.Responses.Add("401", new OpenApiResponse());
        }

        if (!operation.Responses.ContainsKey("403"))
        {
            operation.Responses.Add("403", new OpenApiResponse());
        }
    }
}
