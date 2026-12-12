using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Mappings;
using CallCalendar.Bll.Models;
using CallCalendar.Dal.Abstractions;
using CallCalendar.Dal.Models;

namespace CallCalendar.Bll.Implementations;

internal sealed class MeetingTypeService(IMeetingTypeRepository repository) : IMeetingTypeService
{
    private static readonly HashSet<int> AllowedDurations = [15, 30, 45, 60, 90];

    public IReadOnlyList<MeetingType> GetActiveMeetingTypes()
    {
        return repository.List()
            .Where(record => record.IsActive)
            .Select(record => record.ToDomain())
            .OrderBy(meetingType => meetingType.DurationMinutes)
            .ThenBy(meetingType => meetingType.Title, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public Result<MeetingType> CreateMeetingType(CreateMeetingTypeCommand command)
    {
        var title = command.Title.Trim();
        var description = NormalizeDescription(command.Description);
        var errors = Validate(title, description, command.DurationMinutes);

        if (errors.Count > 0)
        {
            return Result.Validation<MeetingType>("Проверьте поля запроса.");
        }

        var record = new MeetingTypeRecord(
            Guid.NewGuid(),
            title,
            description,
            command.DurationMinutes,
            true);

        if (!repository.TryAdd(record))
        {
            return Result.Failure<MeetingType>(
                "meeting_type_title_taken",
                "Тип встречи с таким названием уже существует.");
        }

        return Result.Ok(record.ToDomain());
    }

    private static List<ResultError> Validate(
        string title,
        string? description,
        int durationMinutes)
    {
        var errors = new List<ResultError>();

        if (title.Length is < 3 or > 100)
        {
            errors.Add(new ResultError(
                nameof(CreateMeetingTypeCommand.Title),
                "Название должно содержать от 3 до 100 символов."));
        }

        if (description is { Length: > 500 })
        {
            errors.Add(new ResultError(
                nameof(CreateMeetingTypeCommand.Description),
                "Описание должно быть не длиннее 500 символов."));
        }

        if (!AllowedDurations.Contains(durationMinutes))
        {
            errors.Add(new ResultError(
                nameof(CreateMeetingTypeCommand.DurationMinutes),
                "Выберите длительность из списка 15, 30, 45, 60 или 90 минут."));
        }

        return errors;
    }

    private static string? NormalizeDescription(string? description)
    {
        var trimmed = description?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
