using System.Net;
using System.Net.Http.Json;

using CallCalendar.Dal.Abstractions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CallCalendar.Api.Tests;

public sealed class LoggingTests
{
    private static readonly DateTimeOffset WindowStart = new(
        2026,
        12,
        13,
        0,
        0,
        0,
        TimeSpan.Zero);

    [Fact]
    public async Task RequestLoggingWritesStartAndCompletionWithMethodPathQueryStatusAndDuration()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/meeting-types?probe=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var entries = factory.Logs.Entries.ToArray();
        Assert.Contains(entries, entry =>
            entry.Level == LogLevel.Information
            && entry.EventId.Id == 1001
            && entry.Message.Contains(
                "GET /api/meeting-types?probe=1",
                StringComparison.Ordinal)
            && entry.Message.Contains("traceId=", StringComparison.Ordinal));

        Assert.Contains(entries, entry =>
            entry.Level == LogLevel.Information
            && entry.EventId.Id == 1002
            && entry.Message.Contains(
                "GET /api/meeting-types?probe=1",
                StringComparison.Ordinal)
            && entry.Message.Contains("-> 200", StringComparison.Ordinal)
            && entry.Message.Contains(" ms", StringComparison.Ordinal));
    }

    [Fact]
    public async Task BusinessLoggingKeepsGuestContactsOutOfLogs()
    {
        using var factory = new FixedTimeFactory(WindowStart);
        var typeId = SeedMeetingType(factory, 30);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/bookings", new
        {
            typeId,
            start = "2026-12-14T07:00:00Z",
            name = "Секретное Имя",
            email = "secret@example.com",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var messages = factory.Logs.Entries
            .Select(entry => entry.Message)
            .ToArray();

        Assert.Contains(messages, message =>
            message.Contains("Booking created", StringComparison.Ordinal));
        Assert.DoesNotContain(messages, message =>
            message.Contains("Секретное Имя", StringComparison.Ordinal));
        Assert.DoesNotContain(messages, message =>
            message.Contains("secret@example.com", StringComparison.Ordinal));
    }

    [Fact]
    public async Task UnexpectedExceptionIsLoggedAsErrorAndRequestFailsWith500()
    {
        using var factory = new ThrowingBookingServiceFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/bookings", new
        {
            typeId = Guid.NewGuid(),
            start = "2026-12-14T07:00:00Z",
            name = "Иван",
            email = "ivan@example.com",
        });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        var entries = factory.Logs.Entries.ToArray();
        Assert.Contains(entries, entry =>
            entry.Level == LogLevel.Error
            && entry.Exception is InvalidOperationException);

        Assert.Contains(entries, entry =>
            entry.Level == LogLevel.Error
            && entry.EventId.Id == 1005
            && entry.Message.Contains("-> 500", StringComparison.Ordinal));
    }

    private static Guid SeedMeetingType(FixedTimeFactory factory, int durationMinutes)
    {
        var repository = factory.Services.GetRequiredService<IMeetingTypeRepository>();
        return repository.Add("Консультация", null, durationMinutes).Id;
    }
}
