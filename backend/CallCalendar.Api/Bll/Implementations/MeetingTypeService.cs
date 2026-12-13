using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Mappings;
using CallCalendar.Bll.Models;
using CallCalendar.Dal.Abstractions;
using CallCalendar.Texts;

namespace CallCalendar.Bll.Implementations;

internal sealed class MeetingTypeService(IMeetingTypeRepository repository) : IMeetingTypeService
{
    private static readonly object WriteGate = new();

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

        var messages = CollectValidationMessages(title, description, command.DurationMinutes);
        if (messages.Count > 0)
        {
            return Result.Validation<MeetingType>(string.Join(" ", messages));
        }

        lock (WriteGate)
        {
            var titleTaken = repository.List().Any(record => string.Equals(
                record.Title.Trim(),
                title,
                StringComparison.OrdinalIgnoreCase));

            if (titleTaken)
            {
                return Result.Failure<MeetingType>(
                    "meeting_type_title_taken",
                    "Тип встречи с таким названием уже существует.");
            }

            var record = repository.Add(title, description, command.DurationMinutes);
            return Result.Ok(record.ToDomain());
        }
    }

    private static List<string> CollectValidationMessages(
        string title,
        string? description,
        int durationMinutes)
    {
        var messages = new List<string>();

        if (title.Length is < MeetingTypeConstraints.TitleMinLength
            or > MeetingTypeConstraints.TitleMaxLength)
        {
            messages.Add(FieldMessages.TitleLength(
                FieldLabels.For(nameof(CreateMeetingTypeCommand.Title))));
        }

        if (description is { Length: > MeetingTypeConstraints.DescriptionMaxLength })
        {
            messages.Add(FieldMessages.DescriptionLength(
                FieldLabels.For(nameof(CreateMeetingTypeCommand.Description))));
        }

        if (!MeetingTypeConstraints.IsAllowedDuration(durationMinutes))
        {
            messages.Add(FieldMessages.DurationAllowed(
                FieldLabels.For(nameof(CreateMeetingTypeCommand.DurationMinutes))));
        }

        return messages;
    }

    private static string? NormalizeDescription(string? description)
    {
        var trimmed = description?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
