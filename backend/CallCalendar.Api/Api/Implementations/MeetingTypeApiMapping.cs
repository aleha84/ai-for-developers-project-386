using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;

namespace CallCalendar.Api.Implementations;

internal static class MeetingTypeApiMapping
{
    public static CreateMeetingTypeCommand ToCommand(this CreateMeetingTypeRequest request)
    {
        return new CreateMeetingTypeCommand(
            request.Title ?? string.Empty,
            request.Description,
            request.DurationMinutes ?? 0);
    }

    public static MeetingTypeResponse ToResponse(this MeetingType meetingType)
    {
        return new MeetingTypeResponse(
            meetingType.Id,
            meetingType.Title,
            meetingType.DurationMinutes,
            meetingType.Description);
    }

    public static ProblemErrorResponse ToResponse(this ResultError error)
    {
        return new ProblemErrorResponse(error.Field, error.Message);
    }
}
