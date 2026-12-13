using System.Globalization;

namespace CallCalendar.Api.Mappings;

internal static class UtcMomentFormat
{
    public static string Format(DateTimeOffset moment)
    {
        return moment
            .ToUniversalTime()
            .ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }
}
