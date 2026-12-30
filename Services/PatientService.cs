using System.Text.RegularExpressions;
using DubIKlen.Data;
using DubIKlen.Models;

namespace DubIKlen.Services;

public sealed class PatientService
{
    private static readonly Regex PersonalNumberRegex = new(@"^[А-ЯЁ]{2}-[0-9]{6}$", RegexOptions.Compiled);
    private readonly PatientRepository _patients;
    private readonly MedicalRecordRepository _records;
    private readonly ChangeLogRepository _logs;

    public PatientService(PatientRepository patients, MedicalRecordRepository records, ChangeLogRepository logs)
    {
        _patients = patients;
        _records = records;
        _logs = logs;
    }

    public List<Patient> GetAll() => _patients.GetAll();

    public int Create(Patient p)
    {
        Validate(p);
        var now = DateTime.Now;
        p.CreatedAt = now;
        p.UpdatedAt = now;
        p.Id = _patients.Insert(p);
        _logs.Insert(new ChangeLog
        {
            PatientId = p.Id,
            ChangedAt = now,
            ChangeDescription = $"Создана карточка пациента: {p.FullName}, личный номер {p.PersonalNumber}"
        });
        return p.Id;
    }

    public void Update(Patient original, Patient edited)
    {
        edited.Id = original.Id;
        Validate(edited);
        var changes = ChangeLogService.BuildPatientChanges(original, edited);
        if (string.IsNullOrEmpty(changes)) return;

        edited.CreatedAt = original.CreatedAt;
        edited.UpdatedAt = DateTime.Now;
        _patients.Update(edited);
        _logs.Insert(new ChangeLog
        {
            PatientId = edited.Id,
            ChangedAt = edited.UpdatedAt,
            ChangeDescription = changes
        });
    }

    public void Validate(Patient p)
    {
        if (string.IsNullOrWhiteSpace(p.LastName)) throw new ValidationException("Укажите фамилию.");
        if (string.IsNullOrWhiteSpace(p.FirstName)) throw new ValidationException("Укажите имя.");
        if (p.BirthDate == default) throw new ValidationException("Укажите дату рождения.");
        if (p.BirthDate.Date > DateTime.Today) throw new ValidationException("Дата рождения не может быть в будущем.");
        if (string.IsNullOrWhiteSpace(p.PersonalNumber)) throw new ValidationException("Укажите личный номер.");
        if (!PersonalNumberRegex.IsMatch(p.PersonalNumber))
            throw new ValidationException("Личный номер должен быть в формате АБ-123456 (2 заглавные русские буквы, тире, 6 цифр).");
        if (string.IsNullOrWhiteSpace(p.Unit)) throw new ValidationException("Укажите подразделение.");
        if (!Lookups.PatientUnits.Contains(p.Unit)) throw new ValidationException("Выберите подразделение из списка.");
        if (string.IsNullOrWhiteSpace(p.Rank)) throw new ValidationException("Укажите звание.");
        if (string.IsNullOrWhiteSpace(p.Position)) throw new ValidationException("Укажите должность.");
        if (_patients.PersonalNumberExists(p.PersonalNumber, p.Id == 0 ? null : p.Id))
            throw new ValidationException("Пациент с таким личным номером уже существует.");
    }

    public string GetLatestStatus(int patientId)
    {
        var records = _records.GetByPatient(patientId);
        return records.Count > 0 ? records[0].Status : "—";
    }
}
