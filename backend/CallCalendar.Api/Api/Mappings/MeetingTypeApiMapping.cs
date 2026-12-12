using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;

namespace CallCalendar.Api.Mappings;

internal static class MeetingTypeApiMapping
{
    public static CreateMeetingTypeCommand ToCommand(this CreateMeetingTypeRequest request)
    {
        // The request validator rejects a missing or invalid title and duration before mapping.
        return new CreateMeetingTypeCommand(
            request.Title!,
            request.Description,
            request.DurationMinutes!.Value);
    }

    public static MeetingTypeResponse ToResponse(this MeetingType meetingType)
    {
        return new MeetingTypeResponse(
            meetingType.Id,
            meetingType.Title,
            meetingType.DurationMinutes,
            meetingType.Description);
    }
}
