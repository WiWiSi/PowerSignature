namespace PowerSignature.Application.DTO;

/// <summary>
/// Запрос на привязку микроконтроллера к оборудованию.
/// </summary>
/// <param name="PMachineId">Идентификатор оборудования.</param>
/// <param name="PMicrocontrollerId">Идентификатор микроконтроллера.</param>
public record AddBindings(
    Guid PMachineId,
    Guid PMicrocontrollerId);
