using CallCalendar.Dal.Abstractions;
using CallCalendar.Dal.Models;

namespace CallCalendar.Dal.Implementations;

internal sealed class BookingRepository : IBookingRepository
{
    private readonly object _gate = new();
    private readonly List<BookingRecord> _records = [];
    private IReadOnlyList<BookingRecord>? _snapshot;

    public IReadOnlyList<BookingRecord> List()
    {
        lock (_gate)
        {
            return _snapshot ??= Array.AsReadOnly(_records.ToArray());
        }
    }

    public BookingRecord Add(Guid meetingTypeId, DateTimeOffset start, string name, string email)
    {
        lock (_gate)
        {
            var record = new BookingRecord(Guid.NewGuid(), meetingTypeId, start, name, email);

            _records.Add(record);
            _snapshot = null;
            return record;
        }
    }
}
