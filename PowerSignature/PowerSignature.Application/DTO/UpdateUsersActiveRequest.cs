namespace PowerSignature.Application.DTO;

/// <summary>
/// Запрос на изменение статуса активности пользователя.
/// </summary>
public class UpdateUsersActiveRequest
{
    /// <summary>
    /// Признак активности учетной записи.
    /// </summary>
    public bool IsActive { get; init; }
}
