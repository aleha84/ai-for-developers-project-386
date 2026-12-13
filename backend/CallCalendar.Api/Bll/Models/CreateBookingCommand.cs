namespace CallCalendar.Bll.Models;

/// <summary>Command for creating a booking.</summary>
/// <param name="MeetingTypeId">Selected meeting type identifier.</param>
/// <param name="Start">Booking start moment in UTC.</param>
/// <param name="Name">Guest name.</param>
/// <param name="Email">Guest email.</param>
public sealed record CreateBookingCommand(
    Guid MeetingTypeId,
    DateTimeOffset Start,
    string Name,
    string Email);
