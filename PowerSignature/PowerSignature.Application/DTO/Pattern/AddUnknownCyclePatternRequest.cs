namespace PowerSignature.Application.DTO.Pattern;

/// <summary>
/// Запрос на добавление неизвестного цикла как нового паттерна.
/// </summary>
public sealed class AddUnknownCyclePatternRequest
{
    /// <summary>
    /// Идентификатор производственного цикла.
    /// </summary>
    public Guid ProductionCycleId { get; init; }

    /// <summary>
    /// Идентификатор детали, для которой создается новый паттерн.
    /// </summary>
    public Guid PartId { get; init; }
}
