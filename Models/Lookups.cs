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
}
