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

        if (!IsValid(title, description, command.DurationMinutes))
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

    private static bool IsValid(
        string title,
        string? description,
        int durationMinutes)
    {
        return title.Length is >= 3 and <= 100
            && description is not { Length: > 500 }
            && AllowedDurations.Contains(durationMinutes);
    }

    private static string? NormalizeDescription(string? description)
    {
        var trimmed = description?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
