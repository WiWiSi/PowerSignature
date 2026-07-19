namespace PowerSignature.Application.DTO;

/// <summary>
/// Запрос на добавление оборудования.
/// </summary>
/// <param name="PName">Наименование оборудования.</param>
/// <param name="PInventoryName">Инвентарный номер оборудования.</param>
/// <param name="PTypeName">Наименование типа оборудования.</param>
/// <param name="PWorkshopName">Наименование цеха.</param>
/// <param name="PSectionName">Наименование участка.</param>
public record AddMachines(
    string PName,
    string PInventoryName,
    string PTypeName,
    string PWorkshopName,
    string PSectionName);
