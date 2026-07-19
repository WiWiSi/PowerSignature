using System.ComponentModel;

namespace PowerSignature.Application.DTO;

/// <summary>
/// Запрос на аутентификацию пользователя по логину и паролю.
/// </summary>
/// <param name="Login">Учетное имя пользователя.</param>
/// <param name="Password">Пароль пользователя.</param>
public record LoginRequest(string Login, string Password);

/// <summary>
/// Полная пара токенов и информация о пользователе после успешной аутентификации.
/// </summary>
public record AuthResponse(
    Guid UserId,
    string LastName,
    string FirstName,
    string? Surname,
    string RoleName,
    string RoleCode,
    string AccessToken,
    string RefreshToken);

/// <summary>
/// Ответ на успешный вход пользователя.
/// </summary>
/// <param name="UserId">Идентификатор пользователя.</param>
/// <param name="LastName">Фамилия пользователя.</param>
/// <param name="FirstName">Имя пользователя.</param>
/// <param name="Surname">Отчество пользователя.</param>
/// <param name="RoleName">Наименование роли.</param>
/// <param name="RoleCode">Системный код роли.</param>
/// <param name="AccessToken">JWT access token.</param>
public record LoginResponseDto(
    Guid UserId,
    string LastName,
    string FirstName,
    string? Surname,
    string RoleName,
    string RoleCode,
    string AccessToken);

/// <summary>
/// Ответ на успешное обновление access token.
/// </summary>
/// <param name="AccessToken">Новый JWT access token.</param>
public record RefreshTokenResponseDto(string AccessToken);

/// <summary>
/// Унифицированный ответ для операций изменения данных.
/// </summary>
/// <param name="Success">Признак успешного выполнения операции.</param>
/// <param name="Message">Текстовое описание результата.</param>
public record OperationResultDto(
    [property: DefaultValue(true)] bool Success,
    [property: DefaultValue("Выполнено")] string Message);

/// <summary>
/// Ответ на создание пользователя.
/// </summary>
/// <param name="Success">Признак успешного выполнения операции.</param>
/// <param name="UserId">Идентификатор созданного пользователя.</param>
/// <param name="Message">Текстовое описание результата.</param>
public record CreateUserResponseDto(bool Success, Guid UserId, string Message);

/// <summary>
/// Модель ошибки API.
/// </summary>
/// <param name="Success">Для ошибки всегда false.</param>
/// <param name="Message">Описание причины ошибки.</param>
public record ErrorResponseDto(
    [property: DefaultValue(false)] bool Success,
    [property: DefaultValue("Описание ошибки.")] string Message);

/// <summary>
/// Запрос на обновление refresh token.
/// </summary>
/// <param name="UserId">Идентификатор пользователя.</param>
/// <param name="RefreshToken">Refresh token пользователя.</param>
public record RefreshRequest(Guid UserId, string RefreshToken);

/// <summary>
/// Запрос на отзыв refresh token.
/// </summary>
/// <param name="UserId">Идентификатор пользователя.</param>
/// <param name="RefreshToken">Refresh token пользователя.</param>
public record LogoutRequest(Guid UserId, string RefreshToken);
