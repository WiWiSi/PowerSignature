namespace PowerSignature.Application.DTO;

/// <summary>
/// Фильтр запроса аналитических показателей по предприятию.
/// </summary>
public sealed class GetEnterpriseAnalyticsRequestDto
{
    /// <summary>
    /// Начало анализируемого периода.
    /// </summary>
    public DateTimeOffset DateFrom { get; set; }

    /// <summary>
    /// Окончание анализируемого периода.
    /// </summary>
    public DateTimeOffset DateTo { get; set; }

    /// <summary>
    /// Идентификатор цеха. Если не задан, используются данные по всем доступным цехам.
    /// </summary>
    public Guid? WorkshopId { get; set; }

    /// <summary>
    /// Идентификатор типа оборудования. Если не задан, фильтр не применяется.
    /// </summary>
    public short? MachineTypeId { get; set; }
}
