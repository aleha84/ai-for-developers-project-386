namespace CallCalendar.Bll.Models;

/// <summary>Availability read request.</summary>
/// <param name="MeetingTypeId">Selected meeting type identifier.</param>
/// <param name="Date">Moscow calendar day to read slots for.</param>
public sealed record AvailabilityQuery(Guid MeetingTypeId, DateOnly Date);
