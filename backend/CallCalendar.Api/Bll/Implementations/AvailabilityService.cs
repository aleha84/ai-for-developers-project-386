using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Models;
using CallCalendar.Dal.Abstractions;

namespace CallCalendar.Bll.Implementations;

internal sealed class AvailabilityService(
    TimeProvider timeProvider,
    IMeetingTypeRepository repository) : IAvailabilityService
{
    public Result<IReadOnlyList<AvailabilitySlot>> GetAvailability(AvailabilityQuery query)
    {
        var now = timeProvider.GetUtcNow();
        var meetingType = repository.List()
            .FirstOrDefault(record => record.Id == query.MeetingTypeId);

        if (meetingType is not { IsActive: true })
        {
            return Result.Failure<IReadOnlyList<AvailabilitySlot>>(
                "meeting_type_not_found",
                "Тип встречи не найден или больше не доступен.");
        }

        var starts = AvailabilityRules.GetStarts(
            query.Date,
            meetingType.DurationMinutes,
            [],
            now);

        var slots = starts
            .Select(start => new AvailabilitySlot(
                start,
                start.AddMinutes(meetingType.DurationMinutes)))
            .ToArray();

        return Result.Ok<IReadOnlyList<AvailabilitySlot>>(slots);
    }
}
