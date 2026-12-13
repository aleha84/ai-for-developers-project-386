namespace CallCalendar.Bll.Models;

/// <summary>Domain booking. The end moment is computed from the current meeting type duration.</summary>
/// <param name="Id">Server-assigned identifier.</param>
/// <param name="MeetingTypeId">Selected meeting type identifier.</param>
/// <param name="Start">Booking start moment in UTC.</param>
/// <param name="End">Booking end moment in UTC.</param>
/// <param name="Name">Guest name.</param>
/// <param name="Email">Guest email.</param>
public sealed record Booking(
    Guid Id,
    Guid MeetingTypeId,
    DateTimeOffset Start,
    DateTimeOffset End,
    string Name,
    string Email);
