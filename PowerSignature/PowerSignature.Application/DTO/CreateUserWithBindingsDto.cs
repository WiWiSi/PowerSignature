namespace PowerSignature.Application.DTO;

/// <summary>
/// Производственная привязка пользователя к цеху и участкам.
/// </summary>
/// <param name="WorkshopName">Наименование цеха.</param>
/// <param name="SectionNames">Список наименований участков.</param>
public record CreateUserBinding(
    string WorkshopName,
    IReadOnlyList<string> SectionNames
);

/// <summary>
/// Данные для создания пользователя с производственными привязками.
/// </summary>
/// <param name="Login">Логин пользователя.</param>
/// <param name="Password">Пароль пользователя.</param>
/// <param name="FirstName">Имя пользователя.</param>
/// <param name="LastName">Фамилия пользователя.</param>
/// <param name="Surname">Отчество пользователя.</param>
/// <param name="RoleCode">Код роли пользователя.</param>
/// <param name="Bindings">Список производственных привязок.</param>
public record CreateUserWithBindingsRequest(
    string Login,
    string Password,
    string FirstName,
    string LastName,
    string? Surname,
    string RoleCode,
    IReadOnlyList<CreateUserBinding>? Bindings
);
