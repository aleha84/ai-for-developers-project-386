using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CallCalendar.Dal.Abstractions;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CallCalendar.Api.Tests;

public sealed class BookingApiTests
{
    private const string BookingsPath = "/api/bookings";
    private const string AvailabilityPath = "/api/availability";
    private const string Monday = "2026-12-14";

    private static readonly DateTimeOffset WindowStart = new(
        2026,
        12,
        13,
        0,
        0,
        0,
        TimeSpan.Zero);

    [Fact]
    public async Task PostBookingCreatesBookingWithComputedEndAndCollectionLocation()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            "2026-12-14T07:00:00Z",
            "  Анна-Мария  ",
            "  anna@example.com  ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(BookingsPath, response.Headers.Location?.OriginalString);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.True(Guid.TryParse(root.GetProperty("id").GetString(), out _));
        Assert.Equal(typeId, root.GetProperty("meetingTypeId").GetGuid());
        Assert.Equal("2026-12-14T07:00:00Z", root.GetProperty("start").GetString());
        Assert.Equal("2026-12-14T07:30:00Z", root.GetProperty("end").GetString());
        Assert.Equal("Анна-Мария", root.GetProperty("name").GetString());
        Assert.Equal("anna@example.com", root.GetProperty("email").GetString());
        Assert.False(root.TryGetProperty("title", out _));
        Assert.False(root.TryGetProperty("status", out _));
    }

    [Fact]
    public async Task PostBookingAcceptsMomentWithExplicitMoscowOffset()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            "2026-12-14T10:00:00+03:00",
            "Иван",
            "ivan@example.com");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("2026-12-14T07:00:00Z", body.RootElement.GetProperty("start").GetString());
        Assert.Equal("2026-12-14T07:30:00Z", body.RootElement.GetProperty("end").GetString());
    }

    [Fact]
    public async Task PostBookingRejectsStartWithoutOffset()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            "2026-12-14T10:00:00",
            "Иван",
            "ivan@example.com");

        await AssertValidationErrorAsync(response, "start");
    }

    [Theory]
    [InlineData("a", "ivan@example.com", "name")]
    [InlineData(" ", "ivan@example.com", "name")]
    [InlineData("Иван", "", "email")]
    [InlineData("Иван", "ivan", "email")]
    [InlineData("Иван", "ivan@", "email")]
    [InlineData("Иван", "@example.com", "email")]
    [InlineData("Иван", "ivan@@example.com", "email")]
    [InlineData("Иван", "ivan@example", "email")]
    [InlineData("Иван", "ivan @example.com", "email")]
    public async Task PostBookingRejectsInvalidGuestFields(
        string name,
        string email,
        string expectedField)
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            "2026-12-14T07:00:00Z",
            name,
            email);

        await AssertValidationErrorAsync(response, expectedField);
    }

    [Fact]
    public async Task PostBookingRejectsTooLongName()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            "2026-12-14T07:00:00Z",
            new string('a', 101),
            "ivan@example.com");

        await AssertValidationErrorAsync(response, "name");
    }

    [Fact]
    public async Task PostBookingRejectsTooLongEmail()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            "2026-12-14T07:00:00Z",
            "Иван",
            $"{new string('a', 190)}@example.com");

        await AssertValidationErrorAsync(response, "email");
    }

    [Fact]
    public async Task PostBookingRejectsMalformedMeetingTypeId()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        using var client = factory.CreateClient();

        using var content = new StringContent(
            """
            {"typeId":"not-a-guid","start":"2026-12-14T07:00:00Z","name":"Иван","email":"ivan@example.com"}
            """,
            System.Text.Encoding.UTF8,
            "application/json");
        using var response = await client.PostAsync(BookingsPath, content);

        await AssertValidationErrorAsync(response, "typeId");
    }

    [Fact]
    public async Task PostBookingRejectsStartOffTheGrid()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            "2026-12-14T07:05:00Z",
            "Иван",
            "ivan@example.com");

        await AssertStartScheduleErrorAsync(response);
    }

    [Theory]
    [InlineData(30, "2026-12-14T06:45:00Z")]
    [InlineData(60, "2026-12-14T14:30:00Z")]
    [InlineData(30, "2026-12-14T15:00:00Z")]
    public async Task PostBookingRejectsStartOutsideWorkingHours(
        int durationMinutes,
        string start)
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, durationMinutes);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            start,
            "Иван",
            "ivan@example.com");

        await AssertStartScheduleErrorAsync(response);
    }

    [Theory]
    [InlineData("2026-12-11T10:00:00+03:00")] // Friday before the window.
    [InlineData("2026-12-28T10:00:00+03:00")] // Monday after the last window day.
    [InlineData("2026-12-26T10:00:00+03:00")] // Saturday inside the window.
    public async Task PostBookingRejectsStartOutsideWorkingDaysOrWindow(string start)
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            start,
            "Иван",
            "ivan@example.com");

        await AssertStartScheduleErrorAsync(response);
    }

    [Fact]
    public async Task PostBookingRejectsStartInThePastAsSlotConflict()
    {
        using var factory = new FixedTimeFactory(new DateTimeOffset(
            2026,
            12,
            14,
            7,
            10,
            0,
            TimeSpan.Zero));
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            "2026-12-14T07:00:00Z",
            "Иван",
            "ivan@example.com");

        await AssertSlotUnavailableAsync(response);
    }

    [Fact]
    public async Task PostBookingRejectsOverlapWithBookingOfAnotherType()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var consultationId = SeedMeetingType(factory, 30, "Консультация");
        var interviewId = SeedMeetingType(factory, 60, "Собеседование");
        using var client = factory.CreateClient();

        using var created = await PostBookingAsync(
            client,
            consultationId,
            "2026-12-14T07:00:00Z",
            "Иван",
            "ivan@example.com");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var response = await PostBookingAsync(
            client,
            interviewId,
            "2026-12-14T07:00:00Z",
            "Пётр",
            "petr@example.com");

        await AssertSlotUnavailableAsync(response);
    }

    [Fact]
    public async Task PostBookingAllowsBackToBackMeetings()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var firstTypeId = SeedMeetingType(factory, 30, "Консультация");
        var secondTypeId = SeedMeetingType(factory, 60, "Собеседование");
        using var client = factory.CreateClient();

        using var first = await PostBookingAsync(
            client,
            firstTypeId,
            "2026-12-14T07:00:00Z",
            "Иван",
            "ivan@example.com");
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var response = await PostBookingAsync(
            client,
            secondTypeId,
            "2026-12-14T07:30:00Z",
            "Пётр",
            "petr@example.com");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostBookingRejectsBookingWhoseTypeIsInactive()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30, isActive: false);
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            typeId,
            "2026-12-14T07:00:00Z",
            "Иван",
            "ivan@example.com");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("meeting_type_deleted", body.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("detail").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task GetAvailabilityStillReturnsNotFoundForInactiveMeetingType()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30, isActive: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"{AvailabilityPath}?meetingTypeId={typeId}&date={Monday}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostBookingRejectsUnsupportedMediaType()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        using var client = factory.CreateClient();
        using var content = new StringContent("typeId=1", System.Text.Encoding.UTF8, "text/plain");

        using var response = await client.PostAsync(BookingsPath, content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(
            "unsupported_media_type",
            body.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task PostBookingUnexpectedErrorReturnsSafeProblemDetails()
    {
        using var factory = new ThrowingBookingServiceFactory();
        using var client = factory.CreateClient();

        using var response = await PostBookingAsync(
            client,
            Guid.NewGuid(),
            "2026-12-14T07:00:00Z",
            "Иван",
            "ivan@example.com");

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
    public async Task ParallelBookingsOfOneSlotLeaveExactlyOneBooking()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 3).Select(index => PostBookingAsync(
                client,
                typeId,
                "2026-12-14T07:00:00Z",
                $"Гость {index}",
                $"guest{index}@example.com")));

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.Equal(2, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));

        foreach (var response in responses)
        {
            response.Dispose();
        }

        var repository = factory.Services.GetRequiredService<IBookingRepository>();
        Assert.Single(repository.List());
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

    private static Task<HttpResponseMessage> PostBookingAsync(
        HttpClient client,
        Guid typeId,
        string start,
        string name,
        string email)
    {
        return client.PostAsJsonAsync(
            BookingsPath,
            new { typeId, start, name, email });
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

    private static async Task AssertStartScheduleErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("validation_failed", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
        Assert.Contains(
            "Начало встречи",
            root.GetProperty("detail").GetString(),
            StringComparison.Ordinal);
        Assert.Empty(root.GetProperty("errors").EnumerateArray());
    }

    private static async Task AssertSlotUnavailableAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        Assert.False(response.Headers.Contains("Retry-After"));

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("slot_unavailable", body.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("detail").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("traceId").GetString()));
    }
}
