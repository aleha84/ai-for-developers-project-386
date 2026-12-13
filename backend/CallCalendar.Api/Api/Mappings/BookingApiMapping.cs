using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;

namespace CallCalendar.Api.Mappings;

internal static class BookingApiMapping
{
    public static BookingResponse ToResponse(this Booking booking)
    {
        return new BookingResponse(
            booking.Id,
            booking.MeetingTypeId,
            UtcMomentFormat.Format(booking.Start),
            UtcMomentFormat.Format(booking.End),
            booking.Name,
            booking.Email);
    }
}
