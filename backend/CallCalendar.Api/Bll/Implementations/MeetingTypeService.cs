using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Mappings;
using CallCalendar.Bll.Models;
using CallCalendar.Bll.Rules;
using CallCalendar.Dal.Abstractions;
using CallCalendar.Texts;

using Microsoft.Extensions.Logging;

namespace CallCalendar.Bll.Implementations;

internal sealed partial class MeetingTypeService(
    IMeetingTypeRepository repository,
    ILogger<MeetingTypeService> logger) : IMeetingTypeService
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
            var validationResult = Result.Validation<MeetingType>(string.Join(" ", messages));
            LogMeetingTypeRejected(
                logger,
                validationResult.ErrorCode ?? "internal_error",
                title);
            return validationResult;
        }

        Result<MeetingType> result;

        lock (WriteGate)
        {
            result = CreateMeetingTypeCore(title, description, command.DurationMinutes);
        }

        if (result.Success)
        {
            var meetingType = result.Payload;
            LogMeetingTypeCreated(
                logger,
                meetingType.Id,
                meetingType.Title,
                meetingType.DurationMinutes);
        }
        else
        {
            LogMeetingTypeRejected(
                logger,
                result.ErrorCode ?? "internal_error",
                title);
        }

        return result;
    }

    private Result<MeetingType> CreateMeetingTypeCore(
        string title,
        string? description,
        int durationMinutes)
    {
        var titleTaken = repository.List().Any(record => string.Equals(
            record.Title.Trim(),
            title,
            StringComparison.OrdinalIgnoreCase));

        if (titleTaken)
        {
            return Result.Failure<MeetingType>("meeting_type_title_taken");
        }

        var record = repository.Add(title, description, durationMinutes);
        return Result.Ok(record.ToDomain());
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

    [LoggerMessage(
        EventId = 2001,
        Level = LogLevel.Information,
        Message = "Meeting type created: {MeetingTypeId} title {Title} duration {DurationMinutes}")]
    private static partial void LogMeetingTypeCreated(
        ILogger logger,
        Guid meetingTypeId,
        string title,
        int durationMinutes);

    [LoggerMessage(
        EventId = 2002,
        Level = LogLevel.Information,
        Message = "Meeting type rejected: {Reason} title {Title}")]
    private static partial void LogMeetingTypeRejected(
        ILogger logger,
        string reason,
        string title);
}
