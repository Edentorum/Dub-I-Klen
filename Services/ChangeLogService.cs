using System.Globalization;
using DubIKlen.Models;

namespace DubIKlen.Services;

public static class ChangeLogService
{
    public static string BuildPatientChanges(Patient oldP, Patient newP)
    {
        var parts = new List<string>();
        AddDiff(parts, "Фамилия", oldP.LastName, newP.LastName);
        AddDiff(parts, "Имя", oldP.FirstName, newP.FirstName);
        AddDiff(parts, "Отчество", oldP.MiddleName, newP.MiddleName);
        AddDiff(parts, "Дата рождения", FormatDate(oldP.BirthDate), FormatDate(newP.BirthDate));
        AddDiff(parts, "Личный номер", oldP.PersonalNumber, newP.PersonalNumber);
        AddDiff(parts, "Подразделение", oldP.Unit, newP.Unit);
        AddDiff(parts, "Звание", oldP.Rank, newP.Rank);
        AddDiff(parts, "Должность", oldP.Position, newP.Position);
        AddDiff(parts, "Телефон", oldP.Phone, newP.Phone);
        AddDiff(parts, "Telegram", oldP.Telegram, newP.Telegram);
        AddDiff(parts, "Макс", oldP.MaxAccount, newP.MaxAccount);
        return string.Join("; ", parts);
    }

    public static string BuildRecordChanges(MedicalRecord oldR, MedicalRecord newR)
    {
        var parts = new List<string>();
        AddDiff(parts, "Дата происшествия", FormatDate(oldR.IncidentDate), FormatDate(newR.IncidentDate));
        AddDiff(parts, "Описание", oldR.Description, newR.Description);
        AddDiff(parts, "Статус", oldR.Status, newR.Status);
        AddDiff(parts, "Состояние", oldR.Condition, newR.Condition);
        AddDiff(parts, "Болеет до", FormatDateNullable(oldR.SickUntilDate), FormatDateNullable(newR.SickUntilDate));
        AddDiff(parts, "Подразделение", oldR.Unit, newR.Unit);
        AddDiff(parts, "Дата перевода", FormatDateNullable(oldR.TransferDate), FormatDateNullable(newR.TransferDate));
        return string.Join("; ", parts);
    }

    private static void AddDiff(List<string> parts, string label, string? oldValue, string? newValue)
    {
        if (string.Equals(oldValue ?? string.Empty, newValue ?? string.Empty, StringComparison.Ordinal)) return;
        parts.Add($"{label}: '{(oldValue ?? string.Empty)}' -> '{(newValue ?? string.Empty)}'");
    }

    public static string FormatDate(DateTime value) =>
        value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    public static string FormatDateNullable(DateTime? value) =>
        value.HasValue ? FormatDate(value.Value) : string.Empty;
}
