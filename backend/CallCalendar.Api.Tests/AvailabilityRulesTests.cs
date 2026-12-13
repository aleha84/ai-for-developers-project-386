using CallCalendar.Bll.Models;
using CallCalendar.Bll.Rules;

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
    [InlineData(2026, 12, 11)] // Friday before the window.
    [InlineData(2026, 12, 28)] // Monday after the last window day.
    public void GetStartsReturnsNothingOutsideBookingWindowOnWorkingDays(int year, int month, int day)
    {
        var starts = AvailabilityRules.GetStarts(
            new DateOnly(year, month, day),
            30,
            [],
            WindowStart);

        Assert.Empty(starts);
    }

    [Fact]
    public void GetStartsFillsTheLastWorkingDayInsideTheWindowAndSkipsTheWeekendAfterIt()
    {
        // The window with the fixed clock is 2026-12-13..2026-12-26; the last day is a Saturday,
        // so 2026-12-25 is the last working day inside it.
        var lastWorkingDay = new DateOnly(2026, 12, 25);
        var lastWindowDay = new DateOnly(2026, 12, 26);

        Assert.NotEmpty(AvailabilityRules.GetStarts(lastWorkingDay, 30, [], WindowStart));
        Assert.Empty(AvailabilityRules.GetStarts(lastWindowDay, 30, [], WindowStart));
    }

    [Fact]
    public void GetStartsStopsAtTheLastWindowDayEvenWhenTheDayAfterItIsAWorkingDay()
    {
        // With "now" on Monday 2026-12-14 the window is 2026-12-14..2026-12-27, and the day after
        // the window is Monday 2026-12-28: a working day, so the bound is not hidden by the
        // weekend shortcut. Widening the window by one day would fill 2026-12-28 and fail here.
        var now = Moscow(2026, 12, 14, 9, 0);
        var lastWorkingDayInsideWindow = new DateOnly(2026, 12, 25);
        var firstWorkingDayAfterWindow = new DateOnly(2026, 12, 28);

        Assert.NotEmpty(AvailabilityRules.GetStarts(lastWorkingDayInsideWindow, 30, [], now));
        Assert.Empty(AvailabilityRules.GetStarts(firstWorkingDayAfterWindow, 30, [], now));
    }

    [Theory]
    [InlineData(2026, 12, 11)] // Friday before the window.
    [InlineData(2026, 12, 28)] // Monday after the last window day.
    public void IsValidStartRejectsWorkingDaysOutsideBookingWindow(int year, int month, int day)
    {
        var start = new DateTimeOffset(year, month, day, 10, 0, 0, TimeSpan.FromHours(3));

        Assert.False(AvailabilityRules.IsValidStart(start, 30, WindowStart));
    }

    [Fact]
    public void IsValidStartAcceptsLastWorkingDayInsideWindow()
    {
        var start = new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.FromHours(3));

        Assert.True(AvailabilityRules.IsValidStart(start, 30, WindowStart));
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

    [Fact]
    public void IsOccupiedBlocksOverlapAndAllowsBackToBackIntervals()
    {
        var busy = new BusyInterval(
            Moscow(2026, 12, 14, 16, 0),
            Moscow(2026, 12, 14, 17, 0));

        Assert.True(AvailabilityRules.IsOccupied(
            Moscow(2026, 12, 14, 16, 45),
            Moscow(2026, 12, 14, 17, 15),
            [busy]));
        Assert.True(AvailabilityRules.IsOccupied(
            Moscow(2026, 12, 14, 15, 30),
            Moscow(2026, 12, 14, 16, 30),
            [busy]));
        Assert.False(AvailabilityRules.IsOccupied(
            Moscow(2026, 12, 14, 17, 0),
            Moscow(2026, 12, 14, 18, 0),
            [busy]));
        Assert.False(AvailabilityRules.IsOccupied(
            Moscow(2026, 12, 14, 15, 0),
            Moscow(2026, 12, 14, 16, 0),
            [busy]));
        Assert.False(AvailabilityRules.IsOccupied(
            Moscow(2026, 12, 14, 16, 0),
            Moscow(2026, 12, 14, 17, 0),
            []));
    }

    private static DateTimeOffset Moscow(int year, int month, int day, int hour, int minute)
    {
        return new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.FromHours(3));
    }
}
