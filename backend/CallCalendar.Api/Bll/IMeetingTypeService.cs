namespace CallCalendar.Bll;

/// <summary>Meeting type business operations.</summary>
public interface IMeetingTypeService
{
    /// <summary>Returns active meeting types ordered by duration and then title.</summary>
    IReadOnlyList<MeetingType> GetActiveMeetingTypes();

    /// <summary>Creates a meeting type.</summary>
    Result<MeetingType> CreateMeetingType(CreateMeetingTypeCommand command);
}
