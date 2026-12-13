using CallCalendar.Dal.Models;

namespace CallCalendar.Dal.Abstractions;

/// <summary>Thread-safe meeting type storage.</summary>
public interface IMeetingTypeRepository
{
    /// <summary>Returns an immutable snapshot of all stored meeting types.</summary>
    IReadOnlyList<MeetingTypeRecord> List();

    /// <summary>Stores a meeting type and returns the stored record with its assigned identifier.</summary>
    MeetingTypeRecord Add(string title, string? description, int durationMinutes, bool isActive = true);
}
