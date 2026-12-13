using System.Globalization;
using System.Text.Json;

using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;
using CallCalendar.Texts;

namespace CallCalendar.Api.Validators;

internal static class CreateBookingRequestValidator
{
    public static CreateBookingCommand? Validate(
        CreateBookingRequest request,
        out IReadOnlyList<ProblemErrorResponse> errors)
    {
        var collected = new List<ProblemErrorResponse>();

        var typeId = ValidateTypeId(request.TypeId, collected);
        var start = ValidateStart(request.Start, collected);
        var name = ValidateName(request.Name, collected);
        var email = ValidateEmail(request.Email, collected);

        errors = collected;

        return typeId is { } bookingTypeId
            && start is { } bookingStart
            && name is not null
            && email is not null
            ? new CreateBookingCommand(bookingTypeId, bookingStart, name, email)
            : null;
    }

    private static Guid? ValidateTypeId(
        string? value,
        List<ProblemErrorResponse> errors)
    {
        if (Guid.TryParse(value, out var typeId))
        {
            return typeId;
        }

        errors.Add(Error(
            nameof(CreateBookingRequest.TypeId),
            string.IsNullOrWhiteSpace(value)
                ? FieldMessages.Required(FieldLabels.For(nameof(CreateBookingCommand.MeetingTypeId)))
                : FieldMessages.InvalidIdentifier(FieldLabels.For(nameof(CreateBookingCommand.MeetingTypeId)))));

        return null;
    }

    /// <summary>
    /// A start without an explicit offset is rejected: System.Text.Json would bind it as the
    /// local time of the server instead of failing, so the offset is checked on the raw string.
    /// </summary>
    private static DateTimeOffset? ValidateStart(
        string? value,
        List<ProblemErrorResponse> errors)
    {
        var label = FieldLabels.For(nameof(CreateBookingCommand.Start));
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            errors.Add(Error(nameof(CreateBookingCommand.Start), FieldMessages.Required(label)));
            return null;
        }

        if (!HasExplicitOffset(trimmed)
            || !DateTimeOffset.TryParse(
                trimmed,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var start))
        {
            errors.Add(Error(nameof(CreateBookingCommand.Start), FieldMessages.StartOffset(label)));
            return null;
        }

        return start.ToUniversalTime();
    }

    private static string? ValidateName(
        string? value,
        List<ProblemErrorResponse> errors)
    {
        var name = value?.Trim();

        if (name is null
            || name.Length is < BookingConstraints.NameMinLength
                or > BookingConstraints.NameMaxLength)
        {
            errors.Add(Error(
                nameof(CreateBookingCommand.Name),
                FieldMessages.NameLength(FieldLabels.For(nameof(CreateBookingCommand.Name)))));
            return null;
        }

        return name;
    }

    private static string? ValidateEmail(
        string? value,
        List<ProblemErrorResponse> errors)
    {
        var label = FieldLabels.For(nameof(CreateBookingCommand.Email));
        var email = value?.Trim();

        if (string.IsNullOrEmpty(email))
        {
            errors.Add(Error(nameof(CreateBookingCommand.Email), FieldMessages.Required(label)));
            return null;
        }

        if (email.Length > BookingConstraints.EmailMaxLength || !HasEmailShape(email))
        {
            errors.Add(Error(nameof(CreateBookingCommand.Email), FieldMessages.EmailFormat(label)));
            return null;
        }

        return email;
    }

    private static bool HasEmailShape(string email)
    {
        if (email.Any(char.IsWhiteSpace))
        {
            return false;
        }

        var atIndex = email.IndexOf('@', StringComparison.Ordinal);
        if (atIndex <= 0 || atIndex != email.LastIndexOf('@'))
        {
            return false;
        }

        var domain = email[(atIndex + 1)..];

        return domain.Length > 0 && domain.Contains('.', StringComparison.Ordinal);
    }

    private static bool HasExplicitOffset(string value)
    {
        const int OffsetLength = 6;

        if (value.Length < OffsetLength)
        {
            return false;
        }

        if (value[^1] is 'Z' or 'z')
        {
            return true;
        }

        return value[^3] == ':'
            && value[^OffsetLength] is '+' or '-'
            && char.IsAsciiDigit(value[^5])
            && char.IsAsciiDigit(value[^4])
            && char.IsAsciiDigit(value[^2])
            && char.IsAsciiDigit(value[^1]);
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
