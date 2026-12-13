namespace CallCalendar.Bll.Models;

/// <summary>Domain availability slot of the selected meeting type.</summary>
/// <param name="Start">Slot start moment in UTC.</param>
/// <param name="End">Slot end moment in UTC.</param>
public sealed record AvailabilitySlot(DateTimeOffset Start, DateTimeOffset End);
