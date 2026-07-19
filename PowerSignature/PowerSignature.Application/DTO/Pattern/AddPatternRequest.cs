namespace PowerSignature.Application.DTO.Pattern;

/// <summary>
/// Запрос на сохранение эталонной токовой сигнатуры.
/// </summary>
public sealed class AddPatternRequest
{
    /// <summary>
    /// Наименование детали или изделия.
    /// </summary>
    public string PartName { get; init; } = null!;

    /// <summary>
    /// Код детали или изделия.
    /// </summary>
    public string PartCode { get; init; } = null!;

    /// <summary>
    /// Произвольное описание детали.
    /// </summary>
    public string? PartDescription { get; init; }

    /// <summary>
    /// Идентификатор оборудования, для которого создается эталон.
    /// </summary>
    public Guid? MachineId { get; init; }

    /// <summary>
    /// Идентификатор производственного цикла, по данным которого строится паттерн.
    /// </summary>
    public Guid ProductionCycleId { get; init; }

    /// <summary>
    /// Нужно ли деактивировать предыдущие паттерны для той же детали.
    /// </summary>
    public bool DeactivatePrevious { get; init; } = true;
}
