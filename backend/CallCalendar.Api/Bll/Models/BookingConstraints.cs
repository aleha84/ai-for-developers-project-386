namespace CallCalendar.Bll.Models;

/// <summary>Booking field rules shared by the API validator and the BLL service.</summary>
public static class BookingConstraints
{
    /// <summary>Minimum guest name length after trimming.</summary>
    public const int NameMinLength = 2;

    /// <summary>Maximum guest name length after trimming.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Maximum guest email length after trimming.</summary>
    public const int EmailMaxLength = 200;
}
