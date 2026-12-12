namespace CallCalendar.Bll.Models;

/// <summary>A field-level validation error.</summary>
/// <param name="Field">Request field name, or <see langword="null"/> for a form-level error.</param>
/// <param name="Message">Human-readable message.</param>
public sealed record ResultError(string? Field, string Message);
