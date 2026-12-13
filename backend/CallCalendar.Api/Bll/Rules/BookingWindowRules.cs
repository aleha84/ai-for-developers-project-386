namespace CallCalendar.Bll.Rules;

/// <summary>Fixed booking window rules: 14 Moscow calendar days starting today.</summary>
public static class BookingWindowRules
{
    /// <summary>Number of calendar days in the booking window.</summary>
    public const int LengthInDays = 14;

    /// <summary>Service time zone used for calendar days and the booking window.</summary>
    public static TimeZoneInfo TimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");

    /// <summary>Returns the Moscow calendar day of a moment; the single home of "today" in Moscow.</summary>
    /// <param name="moment">Moment in any offset.</param>
    public static DateOnly MoscowDate(DateTimeOffset moment)
    {
        return DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(moment, TimeZone).DateTime);
    }
}
