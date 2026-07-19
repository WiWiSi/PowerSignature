using PowerSignature.Application.DTO.Signal;

namespace PowerSignature.Application.Interfaces;

public interface IRabbitMqPublisher
{
    Task PublishAnalysisRequestAsync(AnalysisRequestMessage message, CancellationToken cancellationToken = default);
    Task PublishPatternsUpdateAsync(CancellationToken cancellationToken = default);
}
