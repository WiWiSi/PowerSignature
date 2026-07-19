namespace PowerSignature.Core.OpenApi;

public static class StandardResponseDescriptions
{
    private static readonly IReadOnlyDictionary<string, string> Descriptions = new Dictionary<string, string>
    {
        ["200"] = "Запрос успешно выполнен.",
        ["201"] = "Объект успешно создан.",
        ["204"] = "Запрос успешно выполнен, тело ответа отсутствует.",
        ["400"] = "Некорректные входные данные.",
        ["401"] = "Пользователь не авторизован.",
        ["403"] = "Недостаточно прав для выполнения запроса.",
        ["404"] = "Запрашиваемый объект не найден.",
        ["409"] = "Конфликт данных.",
        ["422"] = "Запрос не может быть обработан.",
        ["500"] = "Внутренняя ошибка сервера."
    };

    public static bool TryGetDescription(string statusCode, out string description)
    {
        return Descriptions.TryGetValue(statusCode, out description!);
    }
}
