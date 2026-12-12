using CallCalendar.Bll.Models;
using CallCalendar.Texts;

namespace CallCalendar.Api.Tests;

public sealed class FieldLabelsTests
{
    [Theory]
    [InlineData(nameof(MeetingType.Title), "Название")]
    [InlineData(nameof(MeetingType.Description), "Описание")]
    [InlineData(nameof(MeetingType.DurationMinutes), "Длительность")]
    public void ForReturnsRussianLabelForMeetingTypeKey(string key, string expected)
    {
        Assert.Equal(expected, FieldLabels.For(key));
    }
}
