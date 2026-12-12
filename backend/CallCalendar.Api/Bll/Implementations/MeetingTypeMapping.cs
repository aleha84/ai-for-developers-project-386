using CallCalendar.Bll.Models;
using CallCalendar.Dal.Models;

namespace CallCalendar.Bll.Implementations;

internal static class MeetingTypeMapping
{
    public static MeetingType ToDomain(this MeetingTypeRecord record)
    {
        return new MeetingType(
            record.Id,
            record.Title,
            record.Description,
            record.DurationMinutes,
            record.IsActive);
    }
}
