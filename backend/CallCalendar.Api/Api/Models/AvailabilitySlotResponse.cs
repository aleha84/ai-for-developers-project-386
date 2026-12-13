namespace CallCalendar.Api.Models;

/// <summary>A free slot of the selected meeting type.</summary>
/// <param name="Start">Slot start moment in UTC.</param>
/// <param name="End">Slot end moment in UTC.</param>
public sealed record AvailabilitySlotResponse(string Start, string End);
