using DubIKlen.Data;
using DubIKlen.Models;

namespace DubIKlen.Services;

public sealed class MedicalRecordService
{
    private readonly MedicalRecordRepository _records;
    private readonly ChangeLogRepository _logs;
    private readonly PatientRepository _patients;

    public MedicalRecordService(MedicalRecordRepository records, ChangeLogRepository logs, PatientRepository patients)
    {
        _records = records;
        _logs = logs;
        _patients = patients;
    }

    public List<MedicalRecord> GetByPatient(int patientId) => _records.GetByPatient(patientId);

    public int Create(MedicalRecord r)
    {
        Validate(r);
        var now = DateTime.Now;
        r.CreatedAt = now;
        r.Id = _records.Insert(r);
        _logs.Insert(new ChangeLog
        {
            PatientId = r.PatientId,
            ChangedAt = now,
            ChangeDescription = $"Добавлена запись от {ChangeLogService.FormatDate(r.IncidentDate)}: Статус '{r.Status}', Состояние '{r.Condition}'"
        });
        return r.Id;
    }

    public void Update(MedicalRecord original, MedicalRecord edited)
    {
        edited.Id = original.Id;
        edited.PatientId = original.PatientId;
        edited.CreatedAt = original.CreatedAt;
        Validate(edited);

        var changes = ChangeLogService.BuildRecordChanges(original, edited);
        if (string.IsNullOrEmpty(changes)) return;

        _records.Update(edited);
        _logs.Insert(new ChangeLog
        {
            PatientId = edited.PatientId,
            ChangedAt = DateTime.Now,
            ChangeDescription = $"Изменена запись от {ChangeLogService.FormatDate(original.IncidentDate)}: {changes}"
        });
    }

    public void Validate(MedicalRecord r)
    {
        if (r.IncidentDate == default) throw new ValidationException("Укажите дату происшествия.");
        if (!Lookups.Statuses.Contains(r.Status)) throw new ValidationException("Выберите статус из списка.");
        if (!Lookups.Conditions.Contains(r.Condition)) throw new ValidationException("Выберите состояние из списка.");

        if (r.Condition == Lookups.ConditionSickUntil)
        {
            if (r.SickUntilDate == null) throw new ValidationException("Укажите дату, до какого числа болеет.");
            if (r.SickUntilDate.Value.Date < r.IncidentDate.Date)
                throw new ValidationException("Дата «болеет до» не может быть раньше даты происшествия.");
        }
        else
        {
            r.SickUntilDate = null;
        }

        // Подразделение записи — «после заболевания»; подразделение карточки пациента — «до заболевания».
        if (string.IsNullOrWhiteSpace(r.Unit)) throw new ValidationException("Выберите подразделение из списка.");
        if (!Lookups.RecordUnits.Contains(r.Unit)) throw new ValidationException("Выберите подразделение из списка.");

        var patientUnit = _patients.GetById(r.PatientId)?.Unit ?? string.Empty;
        if (!string.Equals(patientUnit, r.Unit, StringComparison.Ordinal))
        {
            if (r.TransferDate == null)
                throw new ValidationException("Укажите дату перевода — с какой даты пациент переведён в новое подразделение.");
        }
        else
        {
            r.TransferDate = null;
        }
    }
}
