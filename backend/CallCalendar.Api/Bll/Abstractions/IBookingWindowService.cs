namespace CallCalendar.Bll.Abstractions;

/// <summary>Booking window business operations.</summary>
public interface IBookingWindowService
{
    /// <summary>Returns the booking window dates in ascending order, starting with today in Moscow.</summary>
    IReadOnlyList<DateOnly> GetWindow();
}
