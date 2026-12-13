namespace CallCalendar.Dal.Models;

/// <summary>Stored booking row. The end moment is computed from the current meeting type duration.</summary>
/// <param name="Id">Server-assigned identifier.</param>
/// <param name="MeetingTypeId">Selected meeting type identifier.</param>
/// <param name="Start">Booking start moment in UTC.</param>
/// <param name="Name">Guest name.</param>
/// <param name="Email">Guest email.</param>
public sealed record BookingRecord(
    Guid Id,
    Guid MeetingTypeId,
    DateTimeOffset Start,
    string Name,
    string Email);
