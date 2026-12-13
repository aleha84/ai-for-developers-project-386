using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;

namespace CallCalendar.Api.Mappings;

internal static class AvailabilityApiMapping
{
    public static AvailabilitySlotResponse ToResponse(this AvailabilitySlot slot)
    {
        return new AvailabilitySlotResponse(
            UtcMomentFormat.Format(slot.Start),
            UtcMomentFormat.Format(slot.End));
    }
}
