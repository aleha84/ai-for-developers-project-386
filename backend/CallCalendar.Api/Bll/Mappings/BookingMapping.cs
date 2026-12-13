using CallCalendar.Bll.Models;
using CallCalendar.Dal.Models;

namespace CallCalendar.Bll.Mappings;

internal static class BookingMapping
{
    public static Booking ToDomain(this BookingRecord record, int durationMinutes)
    {
        return new Booking(
            record.Id,
            record.MeetingTypeId,
            record.Start,
            record.Start.AddMinutes(durationMinutes),
            record.Name,
            record.Email);
    }

    /// <summary>
    /// Maps stored bookings to occupied half-open intervals using current meeting type durations.
    /// A booking whose meeting type is gone cannot be measured and is skipped.
    /// </summary>
    public static IReadOnlyList<BusyInterval> ToBusyIntervals(
        this IReadOnlyList<BookingRecord> bookings,
        IReadOnlyList<MeetingTypeRecord> meetingTypes)
    {
        var durations = DurationsByMeetingType(meetingTypes);

        return bookings
            .Where(booking => durations.ContainsKey(booking.MeetingTypeId))
            .Select(booking => new BusyInterval(
                booking.Start,
                booking.Start.AddMinutes(durations[booking.MeetingTypeId])))
            .ToArray();
    }

    /// <summary>
    /// Maps stored bookings to domain bookings using current meeting type durations.
    /// A booking whose meeting type is gone cannot be measured and is skipped.
    /// </summary>
    public static IReadOnlyList<Booking> ToDomain(
        this IReadOnlyList<BookingRecord> bookings,
        IReadOnlyList<MeetingTypeRecord> meetingTypes)
    {
        var durations = DurationsByMeetingType(meetingTypes);

        return bookings
            .Where(booking => durations.ContainsKey(booking.MeetingTypeId))
            .Select(booking => booking.ToDomain(durations[booking.MeetingTypeId]))
            .ToArray();
    }

    private static Dictionary<Guid, int> DurationsByMeetingType(
        IReadOnlyList<MeetingTypeRecord> meetingTypes)
    {
        return meetingTypes.ToDictionary(
            meetingType => meetingType.Id,
            meetingType => meetingType.DurationMinutes);
    }
}
