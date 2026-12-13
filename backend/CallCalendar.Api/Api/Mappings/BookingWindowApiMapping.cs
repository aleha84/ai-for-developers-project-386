using System.Globalization;

namespace CallCalendar.Api.Mappings;

internal static class BookingWindowApiMapping
{
    public static string[] ToResponse(this IReadOnlyList<DateOnly> window)
    {
        return window
            .Select(day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            .ToArray();
    }
}
