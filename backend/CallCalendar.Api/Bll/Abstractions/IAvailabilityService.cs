using CallCalendar.Bll.Models;

namespace CallCalendar.Bll.Abstractions;

/// <summary>Availability read operations.</summary>
public interface IAvailabilityService
{
    /// <summary>Returns free slots of one day for the selected meeting type.</summary>
    Result<IReadOnlyList<AvailabilitySlot>> GetAvailability(AvailabilityQuery query);
}
