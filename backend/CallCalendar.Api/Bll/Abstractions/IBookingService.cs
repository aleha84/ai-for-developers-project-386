using CallCalendar.Bll.Models;

namespace CallCalendar.Bll.Abstractions;

/// <summary>Guest booking creation: the only writer of booking records (ADR 0012).</summary>
public interface IBookingService
{
    /// <summary>Creates a booking for the selected meeting type and slot.</summary>
    Result<Booking> CreateBooking(CreateBookingCommand command);
}
