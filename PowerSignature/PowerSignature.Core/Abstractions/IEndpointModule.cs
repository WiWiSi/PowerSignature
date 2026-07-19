namespace PowerSignature.Core.Abstractions;

public interface IEndpointModule
{
    void MapEndpoints(IEndpointRouteBuilder app);
}