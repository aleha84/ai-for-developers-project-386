using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Models;

namespace CallCalendar.Bll.Implementations;

internal sealed class BookingWindowService(TimeProvider timeProvider) : IBookingWindowService
{
    public IReadOnlyList<DateOnly> GetWindow()
    {
        var now = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(now, BookingWindowRules.TimeZone).DateTime);

        var days = new DateOnly[BookingWindowRules.LengthInDays];
        for (var offset = 0; offset < days.Length; offset++)
        {
            days[offset] = today.AddDays(offset);
        }

        return days;
    }
}
