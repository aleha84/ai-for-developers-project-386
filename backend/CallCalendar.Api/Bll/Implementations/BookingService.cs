using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Mappings;
using CallCalendar.Bll.Models;
using CallCalendar.Bll.Rules;
using CallCalendar.Dal.Abstractions;
using CallCalendar.Texts;

namespace CallCalendar.Bll.Implementations;

internal sealed class BookingService(
    TimeProvider timeProvider,
    IMeetingTypeRepository meetingTypeRepository,
    IBookingRepository bookingRepository) : IBookingService
{
    private static readonly object WriteGate = new();

    public Result<Booking> CreateBooking(CreateBookingCommand command)
    {
        lock (WriteGate)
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
    }

    public IReadOnlyList<Booking> GetAllBookings()
    {
        return bookingRepository.List()
            .ToDomain(meetingTypeRepository.List())
            .OrderBy(booking => booking.Start)
            .ToArray();
    }
}
