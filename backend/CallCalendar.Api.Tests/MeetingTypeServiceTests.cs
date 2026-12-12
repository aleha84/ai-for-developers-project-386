using CallCalendar.Bll;
using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Models;
using CallCalendar.Dal.Abstractions;
using CallCalendar.Dal.Models;

using Microsoft.Extensions.DependencyInjection;

namespace CallCalendar.Api.Tests;

public sealed class MeetingTypeServiceTests
{
    private static readonly string[] OrderedTitles = ["Альфа", "Вега", "Бета", "Гамма"];

    [Fact]
    public void GetActiveMeetingTypesFiltersInactiveAndSortsByDurationThenTitle()
    {
        using var provider = CreateProvider(out var repository);
        repository.TryAdd(new MeetingTypeRecord(Guid.NewGuid(), "Бета", null, 30, true));
        repository.TryAdd(new MeetingTypeRecord(Guid.NewGuid(), "Гамма", null, 90, true));
        repository.TryAdd(new MeetingTypeRecord(Guid.NewGuid(), "Альфа", null, 15, true));
        repository.TryAdd(new MeetingTypeRecord(Guid.NewGuid(), "Вега", null, 15, true));
        repository.TryAdd(new MeetingTypeRecord(Guid.NewGuid(), "Скрытый", null, 15, false));

        var service = provider.GetRequiredService<IMeetingTypeService>();

        var result = service.GetActiveMeetingTypes();

        Assert.Equal(
            OrderedTitles,
            result.Select(meetingType => meetingType.Title));
    }

    [Fact]
    public void CreateMeetingTypeReturnsTitleTakenWhenTitleAlreadyExists()
    {
        using var provider = CreateProvider(out _);
        var service = provider.GetRequiredService<IMeetingTypeService>();

        var first = service.CreateMeetingType(
            new CreateMeetingTypeCommand("Консультация", null, 30));
        var second = service.CreateMeetingType(
            new CreateMeetingTypeCommand("  КОНСУЛЬТАЦИЯ  ", null, 60));

        Assert.True(first.Success);
        Assert.False(second.Success);
        Assert.Equal("meeting_type_title_taken", second.ErrorCode);
        Assert.Null(second.Exception);
    }

    [Fact]
    public void CreateMeetingTypeTrimsFieldsAndClearsEmptyDescription()
    {
        using var provider = CreateProvider(out _);
        var service = provider.GetRequiredService<IMeetingTypeService>();

        var result = service.CreateMeetingType(
            new CreateMeetingTypeCommand("  Консультация  ", "   ", 30));

        Assert.True(result.Success);
        var meetingType = Assert.IsType<MeetingType>(result.Payload);
        Assert.Equal("Консультация", meetingType.Title);
        Assert.Null(meetingType.Description);
        Assert.True(meetingType.IsActive);
    }

    [Fact]
    public void CreateMeetingTypeReturnsValidationFailureWithoutException()
    {
        using var provider = CreateProvider(out _);
        var service = provider.GetRequiredService<IMeetingTypeService>();

        var result = service.CreateMeetingType(
            new CreateMeetingTypeCommand("ab", new string('x', 501), 20));

        Assert.False(result.Success);
        Assert.Equal("validation_failed", result.ErrorCode);
        Assert.Null(result.Exception);

        var message = Assert.IsType<string>(result.Message);
        Assert.Contains("Название", message, StringComparison.Ordinal);
        Assert.Contains("Описание", message, StringComparison.Ordinal);
        Assert.Contains("Длительность", message, StringComparison.Ordinal);
    }

    private static ServiceProvider CreateProvider(out IMeetingTypeRepository repository)
    {
        var services = new ServiceCollection();
        services.AddBll();
        var provider = services.BuildServiceProvider();
        repository = provider.GetRequiredService<IMeetingTypeRepository>();
        return provider;
    }
}
