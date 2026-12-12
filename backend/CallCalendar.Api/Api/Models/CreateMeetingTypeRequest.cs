namespace CallCalendar.Api.Models;

/// <summary>Request body for creating a meeting type.</summary>
/// <param name="Title">Meeting type title.</param>
/// <param name="Description">Optional description.</param>
/// <param name="DurationMinutes">Meeting duration in minutes.</param>
public sealed record CreateMeetingTypeRequest(
    string? Title,
    string? Description,
    int? DurationMinutes);
