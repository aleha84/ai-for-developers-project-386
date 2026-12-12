using System.Text.Json.Serialization;

namespace CallCalendar.Api.Models;

/// <summary>A field-level validation error in the problem details envelope.</summary>
/// <param name="Field">Request field in camelCase, or <see langword="null"/>.</param>
/// <param name="Message">Human-readable message.</param>
public sealed record ProblemErrorResponse(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Field,
    string Message);
