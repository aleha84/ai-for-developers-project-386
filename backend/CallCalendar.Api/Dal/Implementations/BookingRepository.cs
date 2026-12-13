using System.Collections.Concurrent;

using CallCalendar.Dal.Abstractions;
using CallCalendar.Dal.Models;

namespace CallCalendar.Dal.Implementations;

internal sealed class BookingRepository : IBookingRepository
{
    private readonly ConcurrentDictionary<Guid, BookingRecord> _records = new();

    public IReadOnlyList<BookingRecord> List()
    {
        return _records.Values.ToArray();
    }

    public void Add(BookingRecord record)
    {
        _records[record.Id] = record;
    }
}
