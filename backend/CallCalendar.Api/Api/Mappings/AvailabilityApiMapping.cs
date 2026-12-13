using System.Globalization;

using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;

namespace CallCalendar.Api.Mappings;

internal static class AvailabilityApiMapping
{
    public static AvailabilitySlotResponse ToResponse(this AvailabilitySlot slot)
    {
        return new AvailabilitySlotResponse(Format(slot.Start), Format(slot.End));
    }

    private static string Format(DateTimeOffset moment)
    {
        return moment
            .ToUniversalTime()
            .ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }
}
