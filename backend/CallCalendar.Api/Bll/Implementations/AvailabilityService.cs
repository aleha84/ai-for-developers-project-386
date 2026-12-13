using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Mappings;
using CallCalendar.Bll.Models;
using CallCalendar.Bll.Rules;
using CallCalendar.Dal.Abstractions;

using Microsoft.Extensions.Logging;

namespace CallCalendar.Bll.Implementations;

internal sealed partial class AvailabilityService(
    TimeProvider timeProvider,
    IMeetingTypeRepository meetingTypeRepository,
    IBookingRepository bookingRepository,
    ILogger<AvailabilityService> logger) : IAvailabilityService
{
    public Result<IReadOnlyList<AvailabilitySlot>> GetAvailability(AvailabilityQuery query)
    {
        var now = timeProvider.GetUtcNow();
        var meetingTypes = meetingTypeRepository.List();
        var meetingType = meetingTypes
            .FirstOrDefault(record => record.Id == query.MeetingTypeId);

        if (meetingType is not { IsActive: true })
        {
            LogAvailabilityRejected(logger, query.MeetingTypeId, query.Date);
            return Result.Failure<IReadOnlyList<AvailabilitySlot>>("meeting_type_not_found");
        }

        var busyIntervals = bookingRepository.List().ToBusyIntervals(meetingTypes);
        var starts = AvailabilityRules.GetStarts(
            query.Date,
            meetingType.DurationMinutes,
            busyIntervals,
            now);

        var slots = starts
            .Select(start => new AvailabilitySlot(
                start,
                start.AddMinutes(meetingType.DurationMinutes)))
            .ToArray();

        LogAvailabilityComputed(logger, query.MeetingTypeId, query.Date, slots.Length);
        return Result.Ok<IReadOnlyList<AvailabilitySlot>>(slots);
    }

    [LoggerMessage(
        EventId = 2201,
        Level = LogLevel.Information,
        Message = "Availability rejected: meeting_type_not_found type {MeetingTypeId} date {Date}")]
    private static partial void LogAvailabilityRejected(
        ILogger logger,
        Guid meetingTypeId,
        DateOnly date);

    [LoggerMessage(
        EventId = 2202,
        Level = LogLevel.Debug,
        Message = "Availability computed: type {MeetingTypeId} date {Date} slots {SlotCount}")]
    private static partial void LogAvailabilityComputed(
        ILogger logger,
        Guid meetingTypeId,
        DateOnly date,
        int slotCount);
}
