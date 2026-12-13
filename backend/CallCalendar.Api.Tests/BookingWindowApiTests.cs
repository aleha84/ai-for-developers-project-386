using System.Globalization;
using System.Net;
using System.Text.Json;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CallCalendar.Api.Tests;

public sealed class BookingWindowApiTests
{
    private const string BookingWindowPath = "/api/booking-window";

    [Fact]
    public async Task GetBookingWindowReturnsFourteenAscendingDatesStartingTodayInMoscow()
    {
        using var factory = new FixedTimeFactory(new DateTimeOffset(
            2026,
            12,
            13,
            9,
            30,
            0,
            TimeSpan.Zero));
        using var client = factory.CreateClient();

        var dates = await GetWindowAsync(client);

        Assert.Equal(14, dates.Count);
        Assert.Equal("2026-12-13", dates[0]);
        Assert.Equal("2026-12-26", dates[13]);
        Assert.Equal(
            dates.OrderBy(date => date, StringComparer.Ordinal).ToArray(),
            dates);
    }

    [Fact]
    public async Task GetBookingWindowUsesMoscowDateWhenUtcDateDiffers()
    {
        using var factory = new FixedTimeFactory(new DateTimeOffset(
            2026,
            12,
            13,
            22,
            15,
            0,
            TimeSpan.Zero));
        using var client = factory.CreateClient();

        var dates = await GetWindowAsync(client);

        Assert.Equal("2026-12-14", dates[0]);
    }

    [Fact]
    public async Task GetBookingWindowCrossesMoscowMidnight()
    {
        using var factory = new FixedTimeFactory(new DateTimeOffset(
            2026,
            12,
            31,
            20,
            59,
            59,
            TimeSpan.Zero));
        using var client = factory.CreateClient();

        var beforeMidnight = await GetWindowAsync(client);
        Assert.Equal("2026-12-31", beforeMidnight[0]);

        factory.Clock.Now = new DateTimeOffset(
            2026,
            12,
            31,
            21,
            0,
            0,
            TimeSpan.Zero);

        var afterMidnight = await GetWindowAsync(client);
        Assert.Equal("2027-01-01", afterMidnight[0]);
    }

    [Fact]
    public async Task GetBookingWindowIsRecomputedOnEachRequest()
    {
        using var factory = new FixedTimeFactory(new DateTimeOffset(
            2026,
            12,
            13,
            9,
            0,
            0,
            TimeSpan.Zero));
        using var client = factory.CreateClient();

        var firstRequest = await GetWindowAsync(client);
        factory.Clock.Now = factory.Clock.Now.AddDays(3);
        var secondRequest = await GetWindowAsync(client);

        Assert.Equal("2026-12-13", firstRequest[0]);
        Assert.Equal("2026-12-16", secondRequest[0]);
    }

    [Fact]
    public async Task GetBookingWindowContainsWeekends()
    {
        using var factory = new FixedTimeFactory(new DateTimeOffset(
            2026,
            12,
            13,
            9,
            0,
            0,
            TimeSpan.Zero));
        using var client = factory.CreateClient();

        var dates = await GetWindowAsync(client);
        var days = dates
            .Select(date => DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Contains(days, day => day.DayOfWeek == DayOfWeek.Saturday);
        Assert.Contains(days, day => day.DayOfWeek == DayOfWeek.Sunday);
    }

    private static async Task<IReadOnlyList<string>> GetWindowAsync(HttpClient client)
    {
        using var response = await client.GetAsync(BookingWindowPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement
            .EnumerateArray()
            .Select(item => item.GetString()!)
            .ToArray();
    }

    private sealed class FixedTimeFactory(DateTimeOffset now) : WebApplicationFactory<Program>
    {
        public FakeTimeProvider Clock { get; } = new(now);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(Clock);
            });
        }
    }

    private sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }
}
