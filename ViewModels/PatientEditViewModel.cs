using DubIKlen.Models;
using DubIKlen.Services;

namespace DubIKlen.ViewModels;

public sealed class PatientEditViewModel : ObservableObject
{
    private readonly PatientService _service;
    private readonly Patient? _original;

    private string _lastName = string.Empty;
    private string _firstName = string.Empty;
    private string _middleName = string.Empty;
    private DateTime? _birthDate;
    private string _personalNumber = string.Empty;
    private string _unit = string.Empty;
    private string _rank = string.Empty;
    private string _position = string.Empty;
    private string _phone = string.Empty;
    private string _telegram = string.Empty;
    private string _maxAccount = string.Empty;
    private string _error = string.Empty;

    public bool IsNew => _original == null;
    public string Title => IsNew ? "Новый пациент" : "Редактирование пациента";
    public Patient? SavedPatient { get; private set; }
    public string Error { get => _error; private set => SetProperty(ref _error, value); }

    public string LastName { get => _lastName; set => SetProperty(ref _lastName, value); }
    public string FirstName { get => _firstName; set => SetProperty(ref _firstName, value); }
    public string MiddleName { get => _middleName; set => SetProperty(ref _middleName, value); }
    public DateTime? BirthDate { get => _birthDate; set => SetProperty(ref _birthDate, value); }
    public string PersonalNumber { get => _personalNumber; set => SetProperty(ref _personalNumber, value); }
    public string Unit { get => _unit; set => SetProperty(ref _unit, value); }
    public string Rank { get => _rank; set => SetProperty(ref _rank, value); }
    public string Position { get => _position; set => SetProperty(ref _position, value); }
    public string Phone { get => _phone; set => SetProperty(ref _phone, value); }
    public string Telegram { get => _telegram; set => SetProperty(ref _telegram, value); }
    public string MaxAccount { get => _maxAccount; set => SetProperty(ref _maxAccount, value); }
    public string[] Units => Lookups.PatientUnits;

    public PatientEditViewModel(Patient? existing, PatientService service)
    {
        _service = service;
        _original = existing;
        if (existing == null) return;

        LastName = existing.LastName;
        FirstName = existing.FirstName;
        MiddleName = existing.MiddleName;
        BirthDate = existing.BirthDate;
        PersonalNumber = existing.PersonalNumber;
        Unit = existing.Unit;
        Rank = existing.Rank;
        Position = existing.Position;
        Phone = existing.Phone;
        Telegram = existing.Telegram;
        MaxAccount = existing.MaxAccount;
    }

    public bool TrySave(out string error)
    {
        var patient = new Patient
        {
            Id = _original?.Id ?? 0,
            LastName = (LastName ?? string.Empty).Trim(),
            FirstName = (FirstName ?? string.Empty).Trim(),
            MiddleName = (MiddleName ?? string.Empty).Trim(),
            BirthDate = BirthDate ?? default,
            PersonalNumber = (PersonalNumber ?? string.Empty).Trim(),
            Unit = (Unit ?? string.Empty).Trim(),
            Rank = (Rank ?? string.Empty).Trim(),
            Position = (Position ?? string.Empty).Trim(),
            Phone = (Phone ?? string.Empty).Trim(),
            Telegram = (Telegram ?? string.Empty).Trim(),
            MaxAccount = (MaxAccount ?? string.Empty).Trim()
        };

        try
        {
            if (_original == null) _service.Create(patient);
            else _service.Update(_original, patient);
            SavedPatient = patient;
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
}
