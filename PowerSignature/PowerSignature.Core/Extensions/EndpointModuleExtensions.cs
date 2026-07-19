using System.Reflection;
using PowerSignature.Core.Abstractions;

namespace PowerSignature.Core.Extensions;

public static class EndpointModuleExtensions
{
    public static void MapEndpointModules(this WebApplication app)
    {
        var modules = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => typeof(IEndpointModule).IsAssignableFrom(t)
                        && t is { IsAbstract: false, IsInterface: false })
            .Select(t => (IEndpointModule)Activator.CreateInstance(t)!)
            .ToList();

        foreach (var module in modules)
            module.MapEndpoints(app);
    }
}