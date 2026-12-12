using System.Text.Json;

using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;
using CallCalendar.Texts;

namespace CallCalendar.Api.Validators;

internal static class CreateMeetingTypeRequestValidator
{
    public static IReadOnlyList<ProblemErrorResponse> Validate(CreateMeetingTypeRequest request)
    {
        var errors = new List<ProblemErrorResponse>();
        var title = request.Title?.Trim();

        if (string.IsNullOrEmpty(title)
            || title.Length is < MeetingTypeConstraints.TitleMinLength
                or > MeetingTypeConstraints.TitleMaxLength)
        {
            errors.Add(Error(
                nameof(request.Title),
                FieldMessages.TitleLength(FieldLabels.For(nameof(request.Title)))));
        }

        var description = request.Description?.Trim();
        if (description is { Length: > MeetingTypeConstraints.DescriptionMaxLength })
        {
            errors.Add(Error(
                nameof(request.Description),
                FieldMessages.DescriptionLength(FieldLabels.For(nameof(request.Description)))));
        }

        if (request.DurationMinutes is not { } durationMinutes
            || !MeetingTypeConstraints.IsAllowedDuration(durationMinutes))
        {
            errors.Add(Error(
                nameof(request.DurationMinutes),
                FieldMessages.DurationAllowed(FieldLabels.For(nameof(request.DurationMinutes)))));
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
