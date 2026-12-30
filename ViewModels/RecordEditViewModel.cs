using System.Collections.ObjectModel;
using DubIKlen.Models;
using DubIKlen.Services;

namespace DubIKlen.ViewModels;

public sealed class RecordEditViewModel : ObservableObject
{
    private readonly int _patientId;
    private readonly string _patientUnit;
    private readonly MedicalRecord? _original;
    private readonly MedicalRecordService _recordService;
    private readonly CertificateService _certificateService;

    private DateTime? _incidentDate;
    private string _description = string.Empty;
    private string _status = Lookups.StatusDub;
    private string _condition = Lookups.ConditionLong;
    private DateTime? _sickUntilDate;
    private string _unit = string.Empty;
    private DateTime? _transferDate;
    private string _error = string.Empty;

    public bool IsNew => _original == null;
    public string Title => IsNew ? "Новая запись" : "Редактирование записи";
    public bool CanManageCertificates => !IsNew;
    public string CertificateHint => IsNew ? "Сохраните запись, чтобы добавить справки." : string.Empty;
    public string Error { get => _error; private set => SetProperty(ref _error, value); }

    public DateTime? IncidentDate { get => _incidentDate; set => SetProperty(ref _incidentDate, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public string Status { get => _status; set => SetProperty(ref _status, value); }

    public string Condition
    {
        get => _condition;
        set
        {
            if (!SetProperty(ref _condition, value)) return;
            OnPropertyChanged(nameof(IsSickUntilEnabled));
        }
    }

    public DateTime? SickUntilDate { get => _sickUntilDate; set => SetProperty(ref _sickUntilDate, value); }
    public bool IsSickUntilEnabled => Condition == Lookups.ConditionSickUntil;
    public string[] Statuses => Lookups.Statuses;
    public string[] Conditions => Lookups.Conditions;

    // Подразделение записи («после заболевания») и дата перевода в новое подразделение.
    public string[] Units => Lookups.RecordUnits;

    public string Unit
    {
        get => _unit;
        set
        {
            if (!SetProperty(ref _unit, value)) return;
            OnPropertyChanged(nameof(IsUnitChanged));
            OnPropertyChanged(nameof(IsTransferDateEnabled));
            if (!IsUnitChanged) TransferDate = null;
        }
    }

    public bool IsUnitChanged => !string.Equals(_unit ?? string.Empty, _patientUnit, StringComparison.Ordinal);
    public bool IsTransferDateEnabled => IsUnitChanged;
    public DateTime? TransferDate { get => _transferDate; set => SetProperty(ref _transferDate, value); }

    public ObservableCollection<CertificateItemViewModel> Certificates { get; } = new();

    public RecordEditViewModel(int patientId, string patientUnit, MedicalRecord? existing, MedicalRecordService recordService, CertificateService certificateService)
    {
        _patientId = patientId;
        _patientUnit = patientUnit ?? string.Empty;
        _original = existing;
        _recordService = recordService;
        _certificateService = certificateService;

        if (existing != null)
        {
            IncidentDate = existing.IncidentDate;
            Description = existing.Description;
            Status = existing.Status;
            Condition = existing.Condition;
            SickUntilDate = existing.SickUntilDate;
            Unit = existing.Unit;
            TransferDate = existing.TransferDate;
        }
        else
        {
            Unit = Lookups.RecordUnits.Contains(_patientUnit) ? _patientUnit : string.Empty;
        }

        ReloadCertificates();
    }

    public void ReloadCertificates()
    {
        Certificates.Clear();
        if (_original == null) return;
        foreach (var certificate in _certificateService.GetByRecord(_original.Id))
            Certificates.Add(new CertificateItemViewModel(certificate));
    }

    public bool TrySave(out string error)
    {
        var record = new MedicalRecord
        {
            Id = _original?.Id ?? 0,
            PatientId = _patientId,
            IncidentDate = IncidentDate ?? default,
            Description = (Description ?? string.Empty).Trim(),
            Status = Status ?? string.Empty,
            Condition = Condition ?? string.Empty,
            SickUntilDate = Condition == Lookups.ConditionSickUntil ? SickUntilDate : null,
            Unit = (Unit ?? string.Empty).Trim(),
            TransferDate = IsUnitChanged ? TransferDate : null,
            CreatedAt = _original?.CreatedAt ?? default
        };

        try
        {
            if (_original == null) _recordService.Create(record);
            else _recordService.Update(_original, record);
            Error = string.Empty;
            error = string.Empty;
            return true;
        }
        catch (ValidationException ex)
        {
            Error = ex.Message;
            error = ex.Message;
            return false;
        }
        catch (Exception ex)
        {
            Error = "Ошибка сохранения: " + ex.Message;
            error = Error;
            return false;
        }
    }

    public void AddCertificate(string filePath, string title)
    {
        if (_original == null) throw new ValidationException("Сначала сохраните запись.");
        _certificateService.Add(_patientId, _original.Id, title, filePath);
        ReloadCertificates();
    }

    public void DeleteCertificate(int certificateId)
    {
        _certificateService.Delete(_patientId, certificateId);
        ReloadCertificates();
    }

    public byte[]? GetCertificateImage(int certificateId) => _certificateService.GetImageData(certificateId);
}
