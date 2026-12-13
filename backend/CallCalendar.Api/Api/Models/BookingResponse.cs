namespace CallCalendar.Api.Models;

/// <summary>A booking created by a guest.</summary>
/// <param name="Id">Server-assigned identifier.</param>
/// <param name="MeetingTypeId">Selected meeting type identifier.</param>
/// <param name="Start">Booking start moment in UTC.</param>
/// <param name="End">Booking end moment in UTC, computed from the current meeting type duration.</param>
/// <param name="Name">Guest name.</param>
/// <param name="Email">Guest email.</param>
public sealed record BookingResponse(
    Guid Id,
    Guid MeetingTypeId,
    string Start,
    string End,
    string Name,
    string Email);
