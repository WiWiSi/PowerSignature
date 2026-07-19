namespace PowerSignature.Application.DTO;

/// <summary>
/// Данные для первичного провизионинга микроконтроллера и подключения к брокеру сообщений.
/// </summary>
public class ResponseDto
{
    /// <summary>
    /// Адрес брокера сообщений или сервера обмена.
    /// </summary>
    public string Host { get; set; } = null!;

    /// <summary>
    /// Порт подключения.
    /// </summary>
    public int Port { get; set; }

    /// <summary>
    /// Имя пользователя для подключения.
    /// </summary>
    public string Username { get; set; } = null!;

    /// <summary>
    /// Пароль для подключения.
    /// </summary>
    public string Password { get; set; } = null!;

    /// <summary>
    /// Дополнительный секрет или ключ, если требуется конфигурацией.
    /// </summary>
    public string? Secret { get; set; } = null!;

    /// <summary>
    /// Имя очереди или топика, используемого устройством.
    /// </summary>
    public string Topic { get; set; } = null!;
}
