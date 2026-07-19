namespace PowerSignature.Application.DTO.Pattern;

/// <summary>
/// Сводная информация о сравнении производственного цикла с эталонным паттерном.
/// </summary>
public sealed class PatternAllInfoResponseDto
{
    public Guid ProductionCycleId { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
    public decimal DurationSec { get; set; }
    public Guid MachineDeviceId { get; set; }
    public Guid MachineId { get; set; }
    public string MachineName { get; set; } = null!;
    public string WorkshopName { get; set; } = null!;
    public string NameSection { get; set; } = null!;
    public Guid? PatternId { get; set; }
    public string? PatternRawUri { get; set; }
    public string? CycleRawUri { get; set; }
    public double Similarity { get; set; }
    public Guid? PartId { get; set; }
    public string? PartName { get; set; }
    public string? PartCode { get; set; }
}
