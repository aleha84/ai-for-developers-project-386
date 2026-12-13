using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Models;
using CallCalendar.Bll.Rules;

namespace CallCalendar.Bll.Implementations;

internal sealed class BookingWindowService(TimeProvider timeProvider) : IBookingWindowService
{
    public IReadOnlyList<DateOnly> GetWindow()
    {
        var today = BookingWindowRules.MoscowDate(timeProvider.GetUtcNow());

        var days = new DateOnly[BookingWindowRules.LengthInDays];
        for (var offset = 0; offset < days.Length; offset++)
        {
            days[offset] = today.AddDays(offset);
        }

        return days;
    }
}
