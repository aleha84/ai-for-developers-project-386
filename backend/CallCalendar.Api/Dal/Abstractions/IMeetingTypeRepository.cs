using CallCalendar.Dal.Models;

namespace CallCalendar.Dal.Abstractions;

/// <summary>Thread-safe meeting type storage.</summary>
public interface IMeetingTypeRepository
{
    /// <summary>Returns an immutable snapshot of all stored meeting types.</summary>
    IReadOnlyList<MeetingTypeRecord> List();

    /// <summary>
    /// Atomically adds a meeting type if no meeting type with the same
    /// case-insensitive trimmed title exists.
    /// </summary>
    /// <returns><see langword="true"/> when the meeting type was added.</returns>
    bool TryAdd(MeetingTypeRecord record);
}
