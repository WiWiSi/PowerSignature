namespace PowerSignature.Application.DTO;

/// <summary>
/// Сводная запись текущего состояния оборудования и привязанного контроллера.
/// </summary>
public sealed class MonitoringRegisterResponseDto
{
    /// <summary>
    /// Идентификатор оборудования.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Наименование оборудования.
    /// </summary>
    public string MachineName { get; set; } = null!;

    /// <summary>
    /// Наименование цеха.
    /// </summary>
    public string WorkshopName { get; set; } = null!;

    /// <summary>
    /// Наименование участка.
    /// </summary>
    public string NameSection { get; set; } = null!;

    /// <summary>
    /// Текущее состояние оборудования.
    /// </summary>
    public string? StatusName { get; set; }

    /// <summary>
    /// Тип оборудования.
    /// </summary>
    public string TypeName { get; set; } = null!;

    /// <summary>
    /// Время завершения последнего зафиксированного состояния.
    /// </summary>
    public DateTimeOffset? EndAt { get; set; }

    /// <summary>
    /// Наименование привязанного микроконтроллера.
    /// </summary>
    public string? MicroName { get; set; }

    /// <summary>
    /// IP-адрес микроконтроллера.
    /// </summary>
    public string? MicroIp { get; set; }

    /// <summary>
    /// UID микроконтроллера в человекочитаемом виде.
    /// </summary>
    public string? Uid { get; set; }
}
