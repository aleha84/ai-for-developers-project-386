using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Models;
using CallCalendar.Bll.Rules;

using Microsoft.Extensions.Logging;

namespace CallCalendar.Bll.Implementations;

internal sealed partial class BookingWindowService(
    TimeProvider timeProvider,
    ILogger<BookingWindowService> logger) : IBookingWindowService
{
    public IReadOnlyList<DateOnly> GetWindow()
    {
        var today = BookingWindowRules.MoscowDate(timeProvider.GetUtcNow());

        var days = new DateOnly[BookingWindowRules.LengthInDays];
        for (var offset = 0; offset < days.Length; offset++)
        {
            days[offset] = today.AddDays(offset);
        }

        LogWindowComputed(logger, days[0], days[^1], days.Length);
        return days;
    }

    [LoggerMessage(
        EventId = 2301,
        Level = LogLevel.Debug,
        Message = "Booking window computed: {FirstDay}..{LastDay} ({DayCount} days)")]
    private static partial void LogWindowComputed(
        ILogger logger,
        DateOnly firstDay,
        DateOnly lastDay,
        int dayCount);
}
