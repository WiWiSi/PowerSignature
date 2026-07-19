namespace PowerSignature.Application.DTO;

/// <summary>
/// Фильтр журнала событий по временному диапазону.
/// </summary>
public sealed class GetEventLogRequestDto
{
    /// <summary>
    /// Начало периода выборки.
    /// </summary>
    public DateTimeOffset DateFrom { get; set; }

    /// <summary>
    /// Конец периода выборки.
    /// </summary>
    public DateTimeOffset DateTo { get; set; }
}
