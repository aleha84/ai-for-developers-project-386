using CallCalendar.Bll.Models;

namespace CallCalendar.Bll.Rules;

/// <summary>Slot grid, booking window and occupancy rules (ADR 0009).</summary>
public static class AvailabilityRules
{
    /// <summary>Grid step in minutes.</summary>
    public const int StepMinutes = 15;

    /// <summary>Working hours start in Moscow.</summary>
    public static TimeOnly WorkingHoursStart { get; } = new(10, 0);

    /// <summary>Working hours end in Moscow.</summary>
    public static TimeOnly WorkingHoursEnd { get; } = new(18, 0);

    /// <summary>Returns start moments of free slots of one Moscow calendar day.</summary>
    /// <param name="date">Moscow calendar day.</param>
    /// <param name="durationMinutes">Meeting duration in minutes.</param>
    /// <param name="busyIntervals">Occupied intervals snapshot.</param>
    /// <param name="now">Single "now" snapshot of the request.</param>
    public static IReadOnlyList<DateTimeOffset> GetStarts(
        DateOnly date,
        int durationMinutes,
        IReadOnlyList<BusyInterval> busyIntervals,
        DateTimeOffset now)
    {
        if (!IsBookableDay(date, now))
        {
            return [];
        }

        var dayStart = AtMoscow(date, WorkingHoursStart);
        var dayEnd = AtMoscow(date, WorkingHoursEnd);
        var starts = new List<DateTimeOffset>();

        for (var start = dayStart; start <= dayEnd; start = start.AddMinutes(StepMinutes))
        {
            var end = start.AddMinutes(durationMinutes);
            if (end > dayEnd || start <= now)
            {
                continue;
            }

            if (IsOccupied(start, end, busyIntervals))
            {
                continue;
            }

            starts.Add(start);
        }

        return starts;
    }

    /// <summary>
    /// Checks a start against the slot grid, working hours and booking window (ADR 0009).
    /// Occupancy and the "strictly in the future" rule are separate conflicts.
    /// </summary>
    /// <param name="start">Candidate start moment.</param>
    /// <param name="durationMinutes">Meeting duration in minutes.</param>
    /// <param name="now">Single "now" snapshot of the request.</param>
    public static bool IsValidStart(
        DateTimeOffset start,
        int durationMinutes,
        DateTimeOffset now)
    {
        var date = BookingWindowRules.MoscowDate(start);
        if (!IsBookableDay(date, now))
        {
            return false;
        }

        var dayStart = AtMoscow(date, WorkingHoursStart);
        var dayEnd = AtMoscow(date, WorkingHoursEnd);
        var minutesFromGridStart = (start - dayStart).TotalMinutes;

        return minutesFromGridStart >= 0
            && minutesFromGridStart % StepMinutes == 0
            && start.AddMinutes(durationMinutes) <= dayEnd;
    }

    /// <summary>
    /// Whether an interval overlaps one of the occupied half-open intervals.
    /// Back-to-back meetings do not overlap: a neighbour's <c>end</c> may equal <paramref name="start"/>.
    /// </summary>
    /// <param name="start">Candidate start moment.</param>
    /// <param name="end">Candidate end moment.</param>
    /// <param name="busyIntervals">Occupied intervals snapshot.</param>
    public static bool IsOccupied(
        DateTimeOffset start,
        DateTimeOffset end,
        IReadOnlyList<BusyInterval> busyIntervals)
    {
        return busyIntervals.Any(busy => start < busy.End && busy.Start < end);
    }

    private static bool IsBookableDay(DateOnly date, DateTimeOffset now)
    {
        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return false;
        }

        var today = BookingWindowRules.MoscowDate(now);
        var lastWindowDay = today.AddDays(BookingWindowRules.LengthInDays - 1);

        return date >= today && date <= lastWindowDay;
    }

    private static DateTimeOffset AtMoscow(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, BookingWindowRules.TimeZone.GetUtcOffset(local));
    }
}
