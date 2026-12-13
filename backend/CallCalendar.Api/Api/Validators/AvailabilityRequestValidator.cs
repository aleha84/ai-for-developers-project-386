using System.Globalization;
using System.Text.Json;

using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;
using CallCalendar.Texts;

namespace CallCalendar.Api.Validators;

internal static class AvailabilityRequestValidator
{
    private const string DateFormat = "yyyy-MM-dd";

    public static AvailabilityQuery? Validate(
        string? meetingTypeId,
        string? date,
        out IReadOnlyList<ProblemErrorResponse> errors)
    {
        var collected = new List<ProblemErrorResponse>();

        var parsedTypeId = ValidateMeetingTypeId(meetingTypeId, collected);
        var parsedDate = ValidateDate(date, collected);

        errors = collected;

        return parsedTypeId is { } typeId && parsedDate is { } day
            ? new AvailabilityQuery(typeId, day)
            : null;
    }

    private static Guid? ValidateMeetingTypeId(
        string? value,
        List<ProblemErrorResponse> errors)
    {
        if (Guid.TryParse(value, out var typeId))
        {
            return typeId;
        }

        errors.Add(Error(
            nameof(AvailabilityQuery.MeetingTypeId),
            string.IsNullOrWhiteSpace(value)
                ? FieldMessages.Required(FieldLabels.For(nameof(AvailabilityQuery.MeetingTypeId)))
                : FieldMessages.InvalidIdentifier(FieldLabels.For(nameof(AvailabilityQuery.MeetingTypeId)))));

        return null;
    }

    private static DateOnly? ValidateDate(string? value, List<ProblemErrorResponse> errors)
    {
        if (DateOnly.TryParseExact(
                value,
                DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            return date;
        }

        errors.Add(Error(
            nameof(AvailabilityQuery.Date),
            string.IsNullOrWhiteSpace(value)
                ? FieldMessages.Required(FieldLabels.For(nameof(AvailabilityQuery.Date)))
                : FieldMessages.InvalidDate(FieldLabels.For(nameof(AvailabilityQuery.Date)))));

        return null;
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
