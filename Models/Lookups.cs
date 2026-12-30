namespace DubIKlen.Models;

public static class Lookups
{
    public const string StatusDub = "Дуб";
    public const string StatusKlen = "Клён";
    public const string StatusSpisan = "Списан";

    public const string ConditionSickUntil = "Болеет до даты";
    public const string ConditionLong = "Длительно";
    public const string ConditionCommission = "Ожидает медицинской комиссии";

    public static readonly string[] Statuses = { StatusDub, StatusKlen, StatusSpisan };
    public static readonly string[] Conditions = { ConditionSickUntil, ConditionLong, ConditionCommission };

    // Подразделения «до заболевания» (карточка пациента).
    public static readonly string[] PatientUnits =
    {
        "ГАДн - Управление",
        "ГАДн - 1ГАБ",
        "ГАДн - 2ГАБ",
        "ГАДн - 3ГАБ",
        "ГАДн - ВУД",
        "ГАДн - ВОД"
    };

    // Подразделения «после заболевания» (запись): те же 6 и в конце «Рез.Бат.».
    public static readonly string[] RecordUnits = PatientUnits.Concat(new[] { "Рез.Бат." }).ToArray();
}
