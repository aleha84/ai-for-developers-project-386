using CallCalendar.Dal.Models;

namespace CallCalendar.Dal.Abstractions;

/// <summary>Thread-safe booking storage.</summary>
public interface IBookingRepository
{
    /// <summary>Returns an immutable snapshot of all stored bookings.</summary>
    IReadOnlyList<BookingRecord> List();

    /// <summary>Adds a booking row.</summary>
    void Add(BookingRecord record);
}
