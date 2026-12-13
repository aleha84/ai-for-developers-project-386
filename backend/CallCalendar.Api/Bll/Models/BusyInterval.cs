namespace CallCalendar.Bll.Models;

/// <summary>Occupied half-open interval <c>[start, end)</c>.</summary>
/// <param name="Start">Occupancy start moment.</param>
/// <param name="End">Occupancy end moment.</param>
public sealed record BusyInterval(DateTimeOffset Start, DateTimeOffset End);
