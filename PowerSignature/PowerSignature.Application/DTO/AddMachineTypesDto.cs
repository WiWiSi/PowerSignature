namespace PowerSignature.Application.DTO;

/// <summary>
/// Запрос на создание нового типа оборудования.
/// </summary>
/// <param name="TypeName">Наименование типа оборудования.</param>
public record AddMachineTypesDto(
    string TypeName
    );
