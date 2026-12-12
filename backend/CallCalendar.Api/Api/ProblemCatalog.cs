namespace CallCalendar.Api;

/// <summary>Error code definition: HTTP status, stable title and safe detail.</summary>
/// <param name="Status">HTTP status code.</param>
/// <param name="Title">Stable short title.</param>
/// <param name="Detail">Safe human-readable explanation.</param>
public sealed record ProblemDefinition(int Status, string Title, string Detail);

/// <summary>Single registry of machine-readable error codes.</summary>
public static class ProblemCatalog
{
    private static readonly Dictionary<string, ProblemDefinition> Definitions =
        new(StringComparer.Ordinal)
        {
            ["validation_failed"] = new(
                400,
                "Проверка данных не пройдена",
                "Проверьте заполнение полей запроса."),
            ["invalid_request"] = new(
                400,
                "Некорректный запрос",
                "Не удалось прочитать тело запроса."),
            ["not_found"] = new(
                404,
                "Ресурс не найден",
                "Запрошенный ресурс не найден."),
            ["method_not_allowed"] = new(
                405,
                "Метод не поддерживается",
                "Этот метод не поддерживается для данного ресурса."),
            ["meeting_type_title_taken"] = new(
                409,
                "Название уже занято",
                "Тип встречи с таким названием уже существует."),
            ["unsupported_media_type"] = new(
                415,
                "Неподдерживаемый тип содержимого",
                "Сервер не поддерживает указанный тип содержимого."),
            ["internal_error"] = new(
                500,
                "Внутренняя ошибка сервера",
                "Произошла непредвиденная ошибка. Попробуйте позже."),
        };

    /// <summary>Returns the definition for a code, falling back to <c>internal_error</c>.</summary>
    public static ProblemDefinition Get(string code)
    {
        return Definitions.TryGetValue(code, out var definition)
            ? definition
            : Definitions["internal_error"];
    }
}
