namespace PowerSignature.Application.DTO;

/// <summary>
/// Запрос на изменение существующей привязки оборудования и микроконтроллера.
/// </summary>
/// <param name="PId">Идентификатор привязки.</param>
/// <param name="PMachineId">Идентификатор оборудования.</param>
/// <param name="PMicrocontrollerId">Идентификатор микроконтроллера.</param>
public record ChangeBindings(
    Guid PId,
    Guid PMachineId,
    Guid PMicrocontrollerId
);
