using System.Text.Json.Serialization;

namespace PowerSignature.Application.DTO.Pattern;

/// <summary>
/// Запрос на сравнение эталонной сигнатуры с производственным циклом.
/// </summary>
public sealed class ComparePatternCycleChartRequestDto
{
    /// <summary>
    /// Идентификатор производственного цикла.
    /// </summary>
    [JsonPropertyName("production_cycle_id")]
    public Guid ProductionCycleId { get; set; }
}
