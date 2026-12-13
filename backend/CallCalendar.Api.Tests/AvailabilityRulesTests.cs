using CallCalendar.Bll.Models;

namespace CallCalendar.Api.Tests;

public sealed class AvailabilityRulesTests
{
    private static readonly DateTimeOffset WindowStart = new(
        2026,
        12,
        13,
        0,
        0,
        0,
        TimeSpan.Zero);
    private static readonly DateOnly Monday = new(2026, 12, 14);

    [Theory]
    [InlineData(2026, 12, 19)]
    [InlineData(2026, 12, 20)]
    public void GetStartsReturnsNothingForWeekend(int year, int month, int day)
    {
        var starts = AvailabilityRules.GetStarts(
            new DateOnly(year, month, day),
            30,
            [],
            WindowStart);

        Assert.Empty(starts);
    }

    [Theory]
    [InlineData(2026, 12, 12)]
    [InlineData(2026, 12, 27)]
    public void GetStartsReturnsNothingOutsideBookingWindow(int year, int month, int day)
    {
        var starts = AvailabilityRules.GetStarts(
            new DateOnly(year, month, day),
            30,
            [],
            WindowStart);

        Assert.Empty(starts);
    }

    [Fact]
    public void GetStartsExcludesStartsThatAlreadyBegan()
    {
        var now = Moscow(2026, 12, 14, 12, 0);

        var starts = AvailabilityRules.GetStarts(Monday, 30, [], now);

        Assert.Equal(Moscow(2026, 12, 14, 12, 15), starts[0]);
        Assert.DoesNotContain(Moscow(2026, 12, 14, 12, 0), starts);
        Assert.All(starts, start => Assert.True(start > now));
    }

    [Fact]
    public void GetStartsKeepsBackToBackStartsAroundBusyInterval()
    {
        var busy = new BusyInterval(
            Moscow(2026, 12, 14, 16, 0),
            Moscow(2026, 12, 14, 17, 0));

        var starts = AvailabilityRules.GetStarts(Monday, 60, [busy], WindowStart);

        Assert.Contains(Moscow(2026, 12, 14, 15, 0), starts);
        Assert.DoesNotContain(Moscow(2026, 12, 14, 16, 0), starts);
        Assert.DoesNotContain(Moscow(2026, 12, 14, 16, 15), starts);
        Assert.Contains(Moscow(2026, 12, 14, 17, 0), starts);
    }

    private static DateTimeOffset Moscow(int year, int month, int day, int hour, int minute)
    {
        return new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.FromHours(3));
    }
}
