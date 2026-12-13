using CallCalendar.Bll.Models;
using CallCalendar.Texts;

namespace CallCalendar.Api.Tests;

public sealed class FieldLabelsTests
{
    [Theory]
    [InlineData(nameof(MeetingType.Title), "Название")]
    [InlineData(nameof(MeetingType.Description), "Описание")]
    [InlineData(nameof(MeetingType.DurationMinutes), "Длительность")]
    [InlineData(nameof(CreateBookingCommand.Start), "Начало встречи")]
    [InlineData(nameof(CreateBookingCommand.Name), "Имя")]
    [InlineData(nameof(CreateBookingCommand.Email), "Email")]
    [InlineData(nameof(AvailabilityQuery.MeetingTypeId), "Тип встречи")]
    [InlineData(nameof(AvailabilityQuery.Date), "Дата")]
    public void ForReturnsRussianLabelForMeetingTypeKey(string key, string expected)
    {
        Assert.Equal(expected, FieldLabels.For(key));
    }

    [Fact]
    public void ForReturnsKeyItselfWhenLabelIsUnknown()
    {
        Assert.Equal("Unknown", FieldLabels.For("Unknown"));
    }
}
