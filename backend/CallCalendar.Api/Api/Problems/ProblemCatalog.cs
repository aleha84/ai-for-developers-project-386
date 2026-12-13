using CallCalendar.Api.Models;

using Microsoft.AspNetCore.Http;

namespace CallCalendar.Api.Problems;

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
            ["meeting_type_not_found"] = new(
                404,
                "Тип встречи не найден",
                "Тип встречи не найден или больше не доступен."),
            ["method_not_allowed"] = new(
                405,
                "Метод не поддерживается",
                "Этот метод не поддерживается для данного ресурса."),
            ["meeting_type_title_taken"] = new(
                409,
                "Название уже занято",
                "Тип встречи с таким названием уже существует."),
            ["meeting_type_deleted"] = new(
                409,
                "Тип встречи недоступен",
                "Тип встречи больше не доступен, обновите список."),
            ["slot_unavailable"] = new(
                409,
                "Слот недоступен",
                "Слот больше недоступен, выберите другое время."),
            ["unsupported_media_type"] = new(
                415,
                "Неподдерживаемый тип содержимого",
                "Сервер не поддерживает указанный тип содержимого."),
            ["internal_error"] = new(
                500,
                "Внутренняя ошибка сервера",
                "Произошла непредвиденная ошибка. Попробуйте позже."),
        };

    /// <summary>Returns the definition for a code or throws when the code is not registered.</summary>
    /// <exception cref="InvalidOperationException">The code is not in the catalog.</exception>
    public static ProblemDefinition Get(string code)
    {
        return Definitions.TryGetValue(code, out var definition)
            ? definition
            : throw new InvalidOperationException($"Unknown problem code '{code}'.");
    }

    /// <summary>Maps a framework-generated status code to a registered problem code.</summary>
    public static string CodeForStatus(int status)
    {
        return status switch
        {
            StatusCodes.Status400BadRequest => "invalid_request",
            StatusCodes.Status404NotFound => "not_found",
            StatusCodes.Status405MethodNotAllowed => "method_not_allowed",
            StatusCodes.Status415UnsupportedMediaType => "unsupported_media_type",
            _ => "internal_error",
        };
    }
}
