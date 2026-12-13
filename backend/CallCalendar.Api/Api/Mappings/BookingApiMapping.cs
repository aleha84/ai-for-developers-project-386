using System.Globalization;

using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;

namespace CallCalendar.Api.Mappings;

internal static class BookingApiMapping
{
    public static CreateBookingCommand ToCommand(this CreateBookingRequest request)
    {
        // The request validator rejects a missing or malformed value before mapping;
        // name and email are trimmed here because the guest may surround them with spaces.
        return new CreateBookingCommand(
            Guid.Parse(request.TypeId!),
            DateTimeOffset.Parse(
                request.Start!.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None).ToUniversalTime(),
            request.Name!.Trim(),
            request.Email!.Trim());
    }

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
