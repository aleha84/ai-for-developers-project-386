using System.Text.Json.Serialization;

namespace CallCalendar.Api.Models;

/// <summary>Public meeting type representation.</summary>
/// <param name="Id">Server-assigned identifier.</param>
/// <param name="Title">Meeting type title.</param>
/// <param name="DurationMinutes">Meeting duration in minutes.</param>
/// <param name="Description">Optional description.</param>
public sealed record MeetingTypeResponse(
    Guid Id,
    string Title,
    int DurationMinutes,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Description);
