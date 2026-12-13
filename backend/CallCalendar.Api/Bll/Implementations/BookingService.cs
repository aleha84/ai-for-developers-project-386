using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Mappings;
using CallCalendar.Bll.Models;
using CallCalendar.Bll.Rules;
using CallCalendar.Dal.Abstractions;
using CallCalendar.Texts;

using Microsoft.Extensions.Logging;

namespace CallCalendar.Bll.Implementations;

internal sealed partial class BookingService(
    TimeProvider timeProvider,
    IMeetingTypeRepository meetingTypeRepository,
    IBookingRepository bookingRepository,
    ILogger<BookingService> logger) : IBookingService
{
    private static readonly object WriteGate = new();

    public Result<Booking> CreateBooking(CreateBookingCommand command)
    {
        Result<Booking> result;

        lock (WriteGate)
        {
            result = CreateBookingCore(command);
        }

        if (result.Success)
        {
            var booking = result.Payload;
            LogBookingCreated(
                logger,
                booking.Id,
                booking.MeetingTypeId,
                booking.Start,
                booking.End);
        }
        else
        {
            LogBookingRejected(
                logger,
                result.ErrorCode ?? "internal_error",
                command.MeetingTypeId,
                command.Start);
        }

        return result;
    }

    public IReadOnlyList<Booking> GetAllBookings()
    {
        var bookings = bookingRepository.List()
            .ToDomain(meetingTypeRepository.List())
            .OrderBy(booking => booking.Start)
            .ToArray();

        LogBookingsListed(logger, bookings.Length);
        return bookings;
    }

    private Result<Booking> CreateBookingCore(CreateBookingCommand command)
    {
        var meetingTypes = meetingTypeRepository.List();
        var meetingType = meetingTypes
            .FirstOrDefault(record => record.Id == command.MeetingTypeId);

        if (meetingType is not { IsActive: true })
        {
            return Result.Failure<Booking>("meeting_type_deleted");
        }

        var now = timeProvider.GetUtcNow();
        if (!AvailabilityRules.IsValidStart(command.Start, meetingType.DurationMinutes, now))
        {
            return Result.Validation<Booking>(
                FieldMessages.StartSchedule(FieldLabels.For(nameof(CreateBookingCommand.Start))));
        }

        var end = command.Start.AddMinutes(meetingType.DurationMinutes);
        var busyIntervals = bookingRepository.List().ToBusyIntervals(meetingTypes);

        if (command.Start <= now
            || AvailabilityRules.IsOccupied(command.Start, end, busyIntervals))
        {
            return Result.Failure<Booking>("slot_unavailable");
        }

        var record = bookingRepository.Add(
            meetingType.Id,
            command.Start,
            command.Name,
            command.Email);

        return Result.Ok(record.ToDomain(meetingType.DurationMinutes));
    }

    [LoggerMessage(
        EventId = 2101,
        Level = LogLevel.Information,
        Message = "Booking created: {BookingId} type {MeetingTypeId} {Start:o}..{End:o}")]
    private static partial void LogBookingCreated(
        ILogger logger,
        Guid bookingId,
        Guid meetingTypeId,
        DateTimeOffset start,
        DateTimeOffset end);

    [LoggerMessage(
        EventId = 2102,
        Level = LogLevel.Information,
        Message = "Booking rejected: {Reason} type {MeetingTypeId} start {Start:o}")]
    private static partial void LogBookingRejected(
        ILogger logger,
        string reason,
        Guid meetingTypeId,
        DateTimeOffset start);

    [LoggerMessage(
        EventId = 2103,
        Level = LogLevel.Debug,
        Message = "Bookings listed: {Count}")]
    private static partial void LogBookingsListed(ILogger logger, int count);
}
