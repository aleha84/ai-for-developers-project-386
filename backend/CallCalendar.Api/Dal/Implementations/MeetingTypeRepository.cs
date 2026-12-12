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

    public bool TryAdd(MeetingTypeRecord record)
    {
        lock (_gate)
        {
            var title = record.Title.Trim();
            var duplicateExists = _records.Any(
                existing => string.Equals(
                    existing.Title.Trim(),
                    title,
                    StringComparison.OrdinalIgnoreCase));

            if (duplicateExists)
            {
                return false;
            }

            _records.Add(record);
            _snapshot = null;
            return true;
        }
    }
}
