using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;
using CallCalendar.Bll.Rules;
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
            errors.Add(FieldError.For(
                nameof(request.Title),
                FieldMessages.TitleLength(FieldLabels.For(nameof(request.Title)))));
        }

        var description = request.Description?.Trim();
        if (description is { Length: > MeetingTypeConstraints.DescriptionMaxLength })
        {
            errors.Add(FieldError.For(
                nameof(request.Description),
                FieldMessages.DescriptionLength(FieldLabels.For(nameof(request.Description)))));
        }

        if (request.DurationMinutes is not { } durationMinutes
            || !MeetingTypeConstraints.IsAllowedDuration(durationMinutes))
        {
            errors.Add(FieldError.For(
                nameof(request.DurationMinutes),
                FieldMessages.DurationAllowed(FieldLabels.For(nameof(request.DurationMinutes)))));
        }

        return errors;
    }
}
