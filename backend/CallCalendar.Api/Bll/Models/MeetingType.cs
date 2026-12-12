namespace CallCalendar.Bll.Models;

/// <summary>Domain meeting type.</summary>
/// <param name="Id">Server-assigned identifier.</param>
/// <param name="Title">Meeting type title.</param>
/// <param name="Description">Optional description.</param>
/// <param name="DurationMinutes">Meeting duration in minutes.</param>
/// <param name="IsActive">Whether guests can see the meeting type.</param>
public sealed record MeetingType(
    Guid Id,
    string Title,
    string? Description,
    int DurationMinutes,
    bool IsActive);
