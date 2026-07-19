namespace PowerSignature.Application.DTO;

/// <summary>
/// Изменяемые поля оборудования.
/// </summary>
public record UpdateMachineRequest(
    string? WorkshopName,
    string? SectionName,
    string InventoryNumber,
    string Name,
    int Type);
