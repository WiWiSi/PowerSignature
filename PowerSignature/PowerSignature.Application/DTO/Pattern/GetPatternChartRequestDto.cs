namespace PowerSignature.Application.DTO.Pattern;

/// <summary>
/// Запрос на получение данных графика эталонной сигнатуры.
/// </summary>
public sealed class GetPatternChartRequestDto
{
    /// <summary>
    /// Путь к raw-файлу сигнатуры в хранилище.
    /// </summary>
    public string RawUri { get; set; } = string.Empty;
}
