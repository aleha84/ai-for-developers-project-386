using CallCalendar.Dal.Models;

namespace CallCalendar.Dal.Abstractions;

/// <summary>Thread-safe booking storage.</summary>
public interface IBookingRepository
{
    /// <summary>Returns an immutable snapshot of all stored bookings.</summary>
    IReadOnlyList<BookingRecord> List();

    /// <summary>Stores a booking and returns the stored record with its assigned identifier.</summary>
    BookingRecord Add(Guid meetingTypeId, DateTimeOffset start, string name, string email);
}
