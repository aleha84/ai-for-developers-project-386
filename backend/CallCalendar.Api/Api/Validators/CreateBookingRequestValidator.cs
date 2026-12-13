using System.Globalization;

using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;
using CallCalendar.Bll.Rules;
using CallCalendar.Texts;

namespace CallCalendar.Api.Validators;

internal static class CreateBookingRequestValidator
{
    public static IReadOnlyList<ProblemErrorResponse> Validate(CreateBookingRequest request)
    {
        var errors = new List<ProblemErrorResponse>();

        ValidateTypeId(request.TypeId, errors);
        ValidateStart(request.Start, errors);
        ValidateName(request.Name, errors);
        ValidateEmail(request.Email, errors);

        return errors;
    }

    private static void ValidateTypeId(
        string? value,
        List<ProblemErrorResponse> errors)
    {
        if (Guid.TryParse(value, out _))
        {
            return;
        }

        errors.Add(FieldError.For(
            nameof(CreateBookingRequest.TypeId),
            string.IsNullOrWhiteSpace(value)
                ? FieldMessages.Required(FieldLabels.For(nameof(CreateBookingCommand.MeetingTypeId)))
                : FieldMessages.InvalidIdentifier(FieldLabels.For(nameof(CreateBookingCommand.MeetingTypeId)))));
    }

    /// <summary>
    /// A start without an explicit offset is rejected: System.Text.Json would bind it as the
    /// local time of the server instead of failing, so the offset is checked on the raw string.
    /// </summary>
    private static void ValidateStart(
        string? value,
        List<ProblemErrorResponse> errors)
    {
        var label = FieldLabels.For(nameof(CreateBookingCommand.Start));
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            errors.Add(FieldError.For(nameof(CreateBookingCommand.Start), FieldMessages.Required(label)));
            return;
        }

        if (!HasExplicitOffset(trimmed)
            || !DateTimeOffset.TryParse(
                trimmed,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out _))
        {
            errors.Add(FieldError.For(nameof(CreateBookingCommand.Start), FieldMessages.StartOffset(label)));
        }
    }

    private static void ValidateName(
        string? value,
        List<ProblemErrorResponse> errors)
    {
        var name = value?.Trim();

        if (name is null
            || name.Length is < BookingConstraints.NameMinLength
                or > BookingConstraints.NameMaxLength)
        {
            errors.Add(FieldError.For(
                nameof(CreateBookingCommand.Name),
                FieldMessages.NameLength(FieldLabels.For(nameof(CreateBookingCommand.Name)))));
        }
    }

    private static void ValidateEmail(
        string? value,
        List<ProblemErrorResponse> errors)
    {
        var label = FieldLabels.For(nameof(CreateBookingCommand.Email));
        var email = value?.Trim();

        if (string.IsNullOrEmpty(email))
        {
            errors.Add(FieldError.For(nameof(CreateBookingCommand.Email), FieldMessages.Required(label)));
            return;
        }

        if (email.Length > BookingConstraints.EmailMaxLength || !HasEmailShape(email))
        {
            errors.Add(FieldError.For(nameof(CreateBookingCommand.Email), FieldMessages.EmailFormat(label)));
        }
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
}
