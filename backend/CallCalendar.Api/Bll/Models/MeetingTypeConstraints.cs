namespace CallCalendar.Bll.Models;

/// <summary>Meeting type rules shared by the API validator and the BLL service.</summary>
public static class MeetingTypeConstraints
{
    /// <summary>Minimum title length after trimming.</summary>
    public const int TitleMinLength = 3;

    /// <summary>Maximum title length after trimming.</summary>
    public const int TitleMaxLength = 100;

    /// <summary>Maximum description length after trimming.</summary>
    public const int DescriptionMaxLength = 500;

    private static readonly int[] AllowedDurations = [15, 30, 45, 60, 90];

    /// <summary>Whether a duration is one of the supported values.</summary>
    public static bool IsAllowedDuration(int durationMinutes)
    {
        return Array.IndexOf(AllowedDurations, durationMinutes) >= 0;
    }
}
