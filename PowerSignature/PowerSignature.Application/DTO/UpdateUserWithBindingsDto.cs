namespace PowerSignature.Application.DTO;

/// <summary>
/// Изменяемые данные пользователя и его производственные привязки.
/// </summary>
/// <param name="FirstName">Имя пользователя.</param>
/// <param name="LastName">Фамилия пользователя.</param>
/// <param name="Surname">Отчество пользователя.</param>
/// <param name="RoleCode">Код роли пользователя.</param>
/// <param name="Bindings">Список производственных привязок.</param>
public record UpdateUserWithBindingsRequest(
    string FirstName,
    string LastName,
    string? Surname,
    string RoleCode,
    IReadOnlyList<CreateUserBinding>? Bindings
);
