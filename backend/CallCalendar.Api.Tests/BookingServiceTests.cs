using CallCalendar.Bll;
using CallCalendar.Bll.Abstractions;
using CallCalendar.Dal.Abstractions;
using CallCalendar.Dal.Models;

using Microsoft.Extensions.DependencyInjection;

namespace CallCalendar.Api.Tests;

public sealed class BookingServiceTests
{
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        15,
        7,
        15,
        0,
        TimeSpan.Zero);

    [Fact]
    public void GetAllBookingsReturnsBookingsWithoutTimeFilter()
    {
        using var provider = CreateProvider(out var meetingTypes, out var bookings);
        var typeId = SeedMeetingType(meetingTypes, 30);
        var pastId = SeedBooking(bookings, typeId, new DateTimeOffset(2026, 12, 10, 7, 0, 0, TimeSpan.Zero));
        var currentId = SeedBooking(bookings, typeId, new DateTimeOffset(2026, 12, 15, 7, 0, 0, TimeSpan.Zero));
        var futureId = SeedBooking(bookings, typeId, new DateTimeOffset(2026, 12, 16, 7, 0, 0, TimeSpan.Zero));

        var service = provider.GetRequiredService<IBookingService>();

        var result = service.GetAllBookings();

        Assert.Equal(new[] { pastId, currentId, futureId }, result.Select(booking => booking.Id));
    }

    [Fact]
    public void GetAllBookingsSortsByStartAscending()
    {
        using var provider = CreateProvider(out var meetingTypes, out var bookings);
        var typeId = SeedMeetingType(meetingTypes, 30);
        SeedBooking(bookings, typeId, new DateTimeOffset(2026, 12, 17, 7, 0, 0, TimeSpan.Zero));
        SeedBooking(bookings, typeId, new DateTimeOffset(2026, 12, 14, 7, 0, 0, TimeSpan.Zero));
        SeedBooking(bookings, typeId, new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.Zero));

        var service = provider.GetRequiredService<IBookingService>();

        var starts = service.GetAllBookings().Select(booking => booking.Start);

        Assert.Equal(starts.OrderBy(start => start), starts);
    }

    [Fact]
    public void GetAllBookingsComputesEndFromCurrentMeetingTypeDuration()
    {
        using var provider = CreateProvider(out var meetingTypes, out var bookings);
        var typeId = SeedMeetingType(meetingTypes, 45);
        var start = new DateTimeOffset(2026, 12, 16, 7, 0, 0, TimeSpan.Zero);
        SeedBooking(bookings, typeId, start);

        var service = provider.GetRequiredService<IBookingService>();

        var booking = Assert.Single(service.GetAllBookings());
        Assert.Equal(start, booking.Start);
        Assert.Equal(start.AddMinutes(45), booking.End);
    }

    [Fact]
    public void GetAllBookingsKeepsBookingsOfInactiveMeetingType()
    {
        using var provider = CreateProvider(out var meetingTypes, out var bookings);
        var typeId = SeedMeetingType(meetingTypes, 30, isActive: false);
        var bookingId = SeedBooking(bookings, typeId, new DateTimeOffset(2026, 12, 16, 7, 0, 0, TimeSpan.Zero));

        var service = provider.GetRequiredService<IBookingService>();

        var booking = Assert.Single(service.GetAllBookings());
        Assert.Equal(bookingId, booking.Id);
    }

    [Fact]
    public void GetAllBookingsReturnsEmptyCollectionWhenNothingIsStored()
    {
        using var provider = CreateProvider(out _, out _);
        var service = provider.GetRequiredService<IBookingService>();

        Assert.Empty(service.GetAllBookings());
    }

    private static ServiceProvider CreateProvider(
        out IMeetingTypeRepository meetingTypes,
        out IBookingRepository bookings)
    {
        var services = new ServiceCollection();
        services.AddBll();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        var provider = services.BuildServiceProvider();
        meetingTypes = provider.GetRequiredService<IMeetingTypeRepository>();
        bookings = provider.GetRequiredService<IBookingRepository>();
        return provider;
    }

    private static Guid SeedMeetingType(
        IMeetingTypeRepository repository,
        int durationMinutes,
        bool isActive = true)
    {
        var record = new MeetingTypeRecord(
            Guid.NewGuid(),
            "Консультация",
            null,
            durationMinutes,
            isActive);
        repository.TryAdd(record);
        return record.Id;
    }

    private static Guid SeedBooking(
        IBookingRepository repository,
        Guid meetingTypeId,
        DateTimeOffset start,
        string name = "Иван",
        string email = "ivan@example.com")
    {
        var record = new BookingRecord(Guid.NewGuid(), meetingTypeId, start, name, email);
        repository.Add(record);
        return record.Id;
    }
}
