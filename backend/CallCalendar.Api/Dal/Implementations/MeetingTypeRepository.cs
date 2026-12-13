using CallCalendar.Dal.Abstractions;
using CallCalendar.Dal.Models;

namespace CallCalendar.Dal.Implementations;

internal sealed class MeetingTypeRepository : IMeetingTypeRepository
{
    private readonly object _gate = new();
    private readonly List<MeetingTypeRecord> _records = [];
    private IReadOnlyList<MeetingTypeRecord>? _snapshot;

    public IReadOnlyList<MeetingTypeRecord> List()
    {
        lock (_gate)
        {
            return _snapshot ??= Array.AsReadOnly(_records.ToArray());
        }
    }

    public MeetingTypeRecord Add(
        string title,
        string? description,
        int durationMinutes,
        bool isActive = true)
    {
        lock (_gate)
        {
            var record = new MeetingTypeRecord(
                Guid.NewGuid(),
                title,
                description,
                durationMinutes,
                isActive);

            _records.Add(record);
            _snapshot = null;
            return record;
        }
    }
}
