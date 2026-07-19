namespace PowerSignature.Application.Interfaces;

public interface IRabbitMqManagementService
{
    Task CreateUser(string username, string password);
    Task SetPermissions(string username, string topic);
    Task SetTopicPermissions(string username, string exchange);
    Task<IReadOnlyCollection<string>> GetConnectedUsernamesAsync(CancellationToken cancellationToken = default);
}
