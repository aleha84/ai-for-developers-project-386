using System.Globalization;
using System.Net;
using System.Text.Json;

using CallCalendar.Dal.Abstractions;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CallCalendar.Api.Tests;

public sealed class AvailabilityApiTests
{
    private const string AvailabilityPath = "/api/availability";
    private const string BookingWindowPath = "/api/booking-window";
    private const string Monday = "2026-12-14";
    private const string LastWorkingDayInWindow = "2026-12-25";
    private const string LastWindowDay = "2026-12-26";
    private static readonly DateTimeOffset WindowStartMorning = new(
        2026,
        12,
        13,
        0,
        0,
        0,
        TimeSpan.Zero);

    [Theory]
    [InlineData(15, "2026-12-14T07:00:00Z", "2026-12-14T14:45:00Z", 32)]
    [InlineData(30, "2026-12-14T07:00:00Z", "2026-12-14T14:30:00Z", 31)]
    [InlineData(45, "2026-12-14T07:00:00Z", "2026-12-14T14:15:00Z", 30)]
    [InlineData(60, "2026-12-14T07:00:00Z", "2026-12-14T14:00:00Z", 29)]
    [InlineData(90, "2026-12-14T07:00:00Z", "2026-12-14T13:30:00Z", 27)]
    public async Task GetAvailabilityReturnsGridWhoseFirstAndLastSlotsFitWorkingHours(
        int durationMinutes,
        string expectedFirstStart,
        string expectedLastStart,
        int expectedCount)
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var typeId = SeedMeetingType(factory, durationMinutes);
        using var client = factory.CreateClient();

        var slots = await GetSlotsAsync(client, typeId, Monday);

        Assert.Equal(expectedCount, slots.Count);
        Assert.Equal(expectedFirstStart, slots[0].Start);
        Assert.Equal(ExpectedEnd(expectedFirstStart, durationMinutes), slots[0].End);
        Assert.Equal(expectedLastStart, slots[^1].Start);
        Assert.Equal("2026-12-14T15:00:00Z", slots[^1].End);
    }

    [Theory]
    [InlineData("2026-12-19")]
    [InlineData("2026-12-20")]
    public async Task GetAvailabilityReturnsEmptyListForWeekendInsideWindow(string date)
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        var slots = await GetSlotsAsync(client, typeId, date);

        Assert.Empty(slots);
    }

    [Theory]
    [InlineData("2026-12-11")] // Friday before the window.
    [InlineData("2026-12-28")] // Monday after the last window day.
    public async Task GetAvailabilityReturnsEmptyListForWorkingDayOutsideWindow(string date)
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        var slots = await GetSlotsAsync(client, typeId, date);

        Assert.Empty(slots);
    }

    [Fact]
    public async Task GetAvailabilityKeepsLastWorkingDayInWindow()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        var slots = await GetSlotsAsync(client, typeId, LastWorkingDayInWindow);

        Assert.NotEmpty(slots);
    }

    [Fact]
    public async Task GetAvailabilityReturnsEmptyListForLastWindowDayBecauseItIsWeekend()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        var window = await GetWindowAsync(client);
        var lastWindowDay = window[^1];

        Assert.Equal(LastWindowDay, lastWindowDay);
        Assert.Equal(
            DayOfWeek.Saturday,
            DateOnly.ParseExact(lastWindowDay, "yyyy-MM-dd", CultureInfo.InvariantCulture).DayOfWeek);

        var slots = await GetSlotsAsync(client, typeId, lastWindowDay);

        Assert.Empty(slots);
    }

    [Theory]
    [InlineData("2026-12-14T06:59:59Z", "2026-12-14T07:00:00Z")]
    [InlineData("2026-12-14T07:00:00Z", "2026-12-14T07:15:00Z")]
    [InlineData("2026-12-14T07:05:00Z", "2026-12-14T07:15:00Z")]
    [InlineData("2026-12-14T07:14:59Z", "2026-12-14T07:15:00Z")]
    [InlineData("2026-12-14T09:00:00Z", "2026-12-14T09:15:00Z")]
    public async Task GetAvailabilityOffersOnlyStartsStrictlyAfterNow(string now, string expectedFirstStart)
    {
        using var factory = new FixedTimeFactory(DateTimeOffset.Parse(
            now,
            CultureInfo.InvariantCulture));
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        var slots = await GetSlotsAsync(client, typeId, Monday);

        Assert.NotEmpty(slots);
        Assert.Equal(expectedFirstStart, slots[0].Start);
        Assert.All(
            slots,
            slot => Assert.True(
                DateTimeOffset.Parse(slot.Start, CultureInfo.InvariantCulture) > DateTimeOffset.Parse(now, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public async Task GetAvailabilityReturnsAscendingSlots()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var typeId = SeedMeetingType(factory, 15);
        using var client = factory.CreateClient();

        var slots = await GetSlotsAsync(client, typeId, Monday);

        var starts = slots
            .Select(slot => DateTimeOffset.Parse(slot.Start, CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Equal(starts.OrderBy(start => start).ToArray(), starts);
        Assert.All(
            starts.Zip(starts.Skip(1)),
            pair => Assert.Equal(TimeSpan.FromMinutes(15), pair.Second - pair.First));
    }

    [Fact]
    public async Task GetAvailabilityReturnsValidationErrorForMalformedDate()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"{AvailabilityPath}?meetingTypeId={typeId}&date=14.12.2026");

        await AssertValidationErrorAsync(response, "date");
    }

    [Fact]
    public async Task GetAvailabilityReturnsValidationErrorForMalformedMeetingTypeId()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"{AvailabilityPath}?meetingTypeId=not-a-guid&date={Monday}");

        await AssertValidationErrorAsync(response, "meetingTypeId");
    }

    [Fact]
    public async Task GetAvailabilityReturnsValidationErrorForMissingMeetingTypeId()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{AvailabilityPath}?date={Monday}");

        await AssertValidationErrorAsync(response, "meetingTypeId");
    }

    [Fact]
    public async Task GetAvailabilityReturnsValidationErrorForMissingDate()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{AvailabilityPath}?meetingTypeId={typeId}");

        await AssertValidationErrorAsync(response, "date");
    }

    [Fact]
    public async Task GetAvailabilityReturnsValidationErrorsForBothMissingParameters()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(AvailabilityPath);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("validation_failed", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));

        var fields = root.GetProperty("errors")
            .EnumerateArray()
            .Select(error => error.GetProperty("field").GetString())
            .ToArray();
        Assert.Contains("meetingTypeId", fields);
        Assert.Contains("date", fields);
    }

    [Fact]
    public async Task GetAvailabilityReturnsNotFoundForUnknownMeetingType()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"{AvailabilityPath}?meetingTypeId={Guid.NewGuid()}&date={Monday}");

        await AssertNotFoundAsync(response);
    }

    [Fact]
    public async Task GetAvailabilityReturnsNotFoundForInactiveMeetingType()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var typeId = SeedMeetingType(factory, 30, isActive: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"{AvailabilityPath}?meetingTypeId={typeId}&date={Monday}");

        await AssertNotFoundAsync(response);
    }

    [Fact]
    public async Task GetAvailabilityUnexpectedErrorReturnsSafeProblemDetails()
    {
        using var factory = new ThrowingAvailabilityServiceFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"{AvailabilityPath}?meetingTypeId={Guid.NewGuid()}&date={Monday}");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("internal_error", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("boom", root.GetProperty("detail").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAvailabilityHidesSlotsOccupiedByBookingOfAnotherType()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var bookedTypeId = SeedMeetingType(factory, 30, "Консультация");
        var queriedTypeId = SeedMeetingType(factory, 15, "Знакомство");
        SeedBooking(factory, bookedTypeId, "2026-12-14T07:00:00Z");
        using var client = factory.CreateClient();

        var slots = await GetSlotsAsync(client, queriedTypeId, Monday);

        var starts = slots
            .Select(slot => DateTimeOffset.Parse(slot.Start, CultureInfo.InvariantCulture))
            .ToArray();
        Assert.DoesNotContain(starts, start => start == ParseMoment("2026-12-14T07:00:00Z"));
        Assert.DoesNotContain(starts, start => start == ParseMoment("2026-12-14T07:15:00Z"));
        Assert.Contains(starts, start => start == ParseMoment("2026-12-14T07:30:00Z"));
    }

    [Fact]
    public async Task GetAvailabilityKeepsBackToBackSlotAvailable()
    {
        using var factory = new FixedTimeFactory(WindowStartMorning);
        var firstTypeId = SeedMeetingType(factory, 30, "Консультация");
        var secondTypeId = SeedMeetingType(factory, 60, "Собеседование");
        SeedBooking(factory, firstTypeId, "2026-12-14T07:00:00Z");
        using var client = factory.CreateClient();

        var slots = await GetSlotsAsync(client, secondTypeId, Monday);

        var starts = slots
            .Select(slot => DateTimeOffset.Parse(slot.Start, CultureInfo.InvariantCulture))
            .ToArray();
        Assert.DoesNotContain(starts, start => start == ParseMoment("2026-12-14T07:00:00Z"));
        Assert.Contains(starts, start => start == ParseMoment("2026-12-14T07:30:00Z"));
    }

    [Fact]
    public async Task GetAvailabilityBlocksStartsUntilInProgressBookingEnds()
    {
        using var factory = new FixedTimeFactory(ParseMoment("2026-12-14T07:20:00Z"));
        var bookedTypeId = SeedMeetingType(factory, 90, "Собеседование");
        var queriedTypeId = SeedMeetingType(factory, 30, "Консультация");
        SeedBooking(factory, bookedTypeId, "2026-12-14T06:45:00Z");
        using var client = factory.CreateClient();

        var slots = await GetSlotsAsync(client, queriedTypeId, Monday);

        Assert.NotEmpty(slots);
        Assert.Equal("2026-12-14T08:15:00Z", slots[0].Start);
    }

    private static Guid SeedMeetingType(
        WebApplicationFactory<Program> factory,
        int durationMinutes,
        string title = "Консультация",
        bool isActive = true)
    {
        var repository = factory.Services.GetRequiredService<IMeetingTypeRepository>();
        var record = repository.Add(title, null, durationMinutes, isActive);
        return record.Id;
    }

    private static void SeedBooking(
        WebApplicationFactory<Program> factory,
        Guid meetingTypeId,
        string start)
    {
        var repository = factory.Services.GetRequiredService<IBookingRepository>();
        repository.Add(
            meetingTypeId,
            ParseMoment(start),
            "Гость",
            "guest@example.com");
    }

    private static DateTimeOffset ParseMoment(string moment)
    {
        return DateTimeOffset.Parse(moment, CultureInfo.InvariantCulture);
    }

    private static async Task<IReadOnlyList<Slot>> GetSlotsAsync(
        HttpClient client,
        Guid meetingTypeId,
        string date)
    {
        using var response = await client.GetAsync(
            $"{AvailabilityPath}?meetingTypeId={meetingTypeId}&date={date}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement
            .EnumerateArray()
            .Select(item => new Slot(
                item.GetProperty("start").GetString()!,
                item.GetProperty("end").GetString()!))
            .ToArray();
    }

    private static async Task<IReadOnlyList<string>> GetWindowAsync(HttpClient client)
    {
        using var response = await client.GetAsync(BookingWindowPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement
            .EnumerateArray()
            .Select(item => item.GetString()!)
            .ToArray();
    }

    private static string ExpectedEnd(string start, int durationMinutes)
    {
        var moment = DateTimeOffset.Parse(start, CultureInfo.InvariantCulture)
            .AddMinutes(durationMinutes);
        return moment.ToUniversalTime().ToString(
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture);
    }

    private static async Task AssertValidationErrorAsync(
        HttpResponseMessage response,
        string expectedField)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("validation_failed", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));

        var fields = root.GetProperty("errors")
            .EnumerateArray()
            .Select(error => error.GetProperty("field").GetString())
            .ToArray();
        Assert.Equal(new[] { expectedField }, fields);
    }

    private static async Task AssertNotFoundAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("meeting_type_not_found", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("detail").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }

    private sealed record Slot(string Start, string End);
}
