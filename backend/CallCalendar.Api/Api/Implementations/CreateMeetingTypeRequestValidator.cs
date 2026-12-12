using System.Text.Json;

using CallCalendar.Api.Models;
using CallCalendar.Texts;

namespace CallCalendar.Api.Implementations;

internal static class CreateMeetingTypeRequestValidator
{
    public static IReadOnlyList<ProblemErrorResponse> Validate(CreateMeetingTypeRequest request)
    {
        var errors = new List<ProblemErrorResponse>();
        var title = request.Title?.Trim();

        if (string.IsNullOrEmpty(title) || title.Length is < 3 or > 100)
        {
            errors.Add(Error(
                nameof(request.Title),
                $"{FieldLabels.For(nameof(request.Title))} должно содержать от 3 до 100 символов."));
        }

        var description = request.Description?.Trim();
        if (description is { Length: > 500 })
        {
            errors.Add(Error(
                nameof(request.Description),
                $"{FieldLabels.For(nameof(request.Description))} должно быть не длиннее 500 символов."));
        }

        if (request.DurationMinutes is not (15 or 30 or 45 or 60 or 90))
        {
            errors.Add(Error(
                nameof(request.DurationMinutes),
                "Выберите длительность из списка 15, 30, 45, 60 или 90 минут."));
        }

        return errors;
    }

    private static ProblemErrorResponse Error(string field, string message)
    {
        return new ProblemErrorResponse(ToCamelCase(field), message);
    }

    private static string ToCamelCase(string fieldName)
    {
        return JsonNamingPolicy.CamelCase.ConvertName(fieldName);
    }
}
