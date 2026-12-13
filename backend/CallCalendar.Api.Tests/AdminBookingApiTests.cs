using System.Net;
using System.Text.Json;

using CallCalendar.Dal.Abstractions;
using CallCalendar.Dal.Models;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CallCalendar.Api.Tests;

public sealed class AdminBookingApiTests
{
    private const string AdminBookingsPath = "/api/admin/bookings";

    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        15,
        7,
        15,
        0,
        TimeSpan.Zero);

    [Fact]
    public async Task GetAdminBookingsReturnsAllBookingsSortedByStartAcrossTypes()
    {
        using var factory = new FixedTimeFactory(Now);
        var meetingTypes = factory.Services.GetRequiredService<IMeetingTypeRepository>();
        var bookings = factory.Services.GetRequiredService<IBookingRepository>();
        var consultationId = SeedMeetingType(meetingTypes, "Консультация", 30);
        var interviewId = SeedMeetingType(meetingTypes, "Собеседование", 60);
        var futureId = SeedBooking(
            bookings,
            interviewId,
            new DateTimeOffset(2026, 12, 16, 7, 0, 0, TimeSpan.Zero),
            "Пётр",
            "petr@example.com");
        var pastId = SeedBooking(
            bookings,
            consultationId,
            new DateTimeOffset(2026, 12, 10, 7, 0, 0, TimeSpan.Zero),
            "Анна",
            "anna@example.com");
        var currentId = SeedBooking(
            bookings,
            consultationId,
            new DateTimeOffset(2026, 12, 15, 7, 0, 0, TimeSpan.Zero),
            "Иван",
            "ivan@example.com");
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(AdminBookingsPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = body.RootElement.EnumerateArray().ToArray();
        Assert.Equal(3, items.Length);
        Assert.Equal(
            new[] { pastId, currentId, futureId },
            items.Select(item => item.GetProperty("id").GetGuid()));

        var current = items[1];
        Assert.Equal(consultationId, current.GetProperty("meetingTypeId").GetGuid());
        Assert.Equal("2026-12-15T07:00:00Z", current.GetProperty("start").GetString());
        Assert.Equal("2026-12-15T07:30:00Z", current.GetProperty("end").GetString());
        Assert.Equal("Иван", current.GetProperty("name").GetString());
        Assert.Equal("ivan@example.com", current.GetProperty("email").GetString());
        Assert.False(current.TryGetProperty("title", out _));
        Assert.False(current.TryGetProperty("status", out _));

        var future = items[2];
        Assert.Equal("2026-12-16T08:00:00Z", future.GetProperty("end").GetString());
    }

    [Fact]
    public async Task GetAdminBookingsReturnsEmptyArrayWithoutBookings()
    {
        using var factory = new FixedTimeFactory(Now);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(AdminBookingsPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("[]", await response.Content.ReadAsStringAsync());
    }

    private static Guid SeedMeetingType(
        IMeetingTypeRepository repository,
        string title,
        int durationMinutes)
    {
        var record = new MeetingTypeRecord(
            Guid.NewGuid(),
            title,
            null,
            durationMinutes,
            true);
        repository.TryAdd(record);
        return record.Id;
    }

    private static Guid SeedBooking(
        IBookingRepository repository,
        Guid meetingTypeId,
        DateTimeOffset start,
        string name,
        string email)
    {
        var record = new BookingRecord(Guid.NewGuid(), meetingTypeId, start, name, email);
        repository.Add(record);
        return record.Id;
    }
}
