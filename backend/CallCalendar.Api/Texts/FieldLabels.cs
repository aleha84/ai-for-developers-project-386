using CallCalendar.Bll.Models;

namespace CallCalendar.Texts;

/// <summary>Human-readable field labels: the single source of field names for API and BLL.</summary>
public static class FieldLabels
{
    /// <summary>Returns the label for a C# property name or the key itself.</summary>
    public static string For(string key)
    {
        return key switch
        {
            nameof(MeetingType.Title) => "Название",
            nameof(MeetingType.Description) => "Описание",
            nameof(MeetingType.DurationMinutes) => "Длительность",
            nameof(AvailabilityQuery.MeetingTypeId) => "Тип встречи",
            nameof(AvailabilityQuery.Date) => "Дата",
            nameof(CreateBookingCommand.Start) => "Начало встречи",
            nameof(CreateBookingCommand.Name) => "Имя",
            nameof(CreateBookingCommand.Email) => "Email",
            _ => key,
        };
    }
}
