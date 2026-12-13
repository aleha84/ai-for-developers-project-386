using CallCalendar.Bll.Models;

namespace CallCalendar.Texts;

/// <summary>Human-readable validation messages shared by API and BLL.</summary>
public static class FieldMessages
{
    /// <summary>Title length rule for the given field label.</summary>
    public static string TitleLength(string label)
    {
        return $"{label}: от 3 до 100 символов.";
    }

    /// <summary>Description length rule for the given field label.</summary>
    public static string DescriptionLength(string label)
    {
        return $"{label}: не длиннее 500 символов.";
    }

    /// <summary>Allowed duration rule for the given field label.</summary>
    public static string DurationAllowed(string label)
    {
        return $"{label}: 15, 30, 45, 60 или 90 минут.";
    }

    /// <summary>Required field rule for the given field label.</summary>
    public static string Required(string label)
    {
        return $"{label}: обязательное поле.";
    }

    /// <summary>Identifier format rule for the given field label.</summary>
    public static string InvalidIdentifier(string label)
    {
        return $"{label}: некорректный идентификатор.";
    }

    /// <summary>Calendar date format rule for the given field label.</summary>
    public static string InvalidDate(string label)
    {
        return $"{label}: ожидается дата в формате ГГГГ-ММ-ДД.";
    }

    /// <summary>Guest name length rule for the given field label.</summary>
    public static string NameLength(string label)
    {
        return $"{label}: от {BookingConstraints.NameMinLength} до {BookingConstraints.NameMaxLength} символов.";
    }

    /// <summary>Guest email format rule for the given field label.</summary>
    public static string EmailFormat(string label)
    {
        return $"{label}: некорректный адрес.";
    }

    /// <summary>Start offset requirement for the given field label.</summary>
    public static string StartOffset(string label)
    {
        return $"{label}: ожидается момент времени со смещением, например 2026-12-14T10:00:00+03:00.";
    }

    /// <summary>Start grid, working hours and booking window rule for the given field label.</summary>
    public static string StartSchedule(string label)
    {
        return $"{label}: выберите время из сетки слотов в рабочих часах и окне записи.";
    }
}
