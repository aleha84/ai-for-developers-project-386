using System.Text.Json;

using CallCalendar.Api.Models;

namespace CallCalendar.Api.Validators;

/// <summary>Builds field-level validation errors with camelCase field names.</summary>
internal static class FieldError
{
    /// <summary>Creates an error for a request field given by its C# property name.</summary>
    /// <param name="field">C# property name of the request field.</param>
    /// <param name="message">Russian message safe to show to the guest.</param>
    public static ProblemErrorResponse For(string field, string message)
    {
        return new ProblemErrorResponse(
            JsonNamingPolicy.CamelCase.ConvertName(field),
            message);
    }
}
