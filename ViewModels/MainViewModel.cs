using System.Collections.ObjectModel;
using DubIKlen.Models;
using DubIKlen.Services;

namespace DubIKlen.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly PatientService _patientService;
    private readonly MedicalRecordService _recordService;
    private readonly UpdateService _updateService;
    private readonly List<PatientRow> _all = new();

    private string _searchText = string.Empty;
    private PatientRow? _selectedPatient;
    private UpdateInfo? _availableUpdate;

    public ObservableCollection<PatientRow> Patients { get; } = new();
    public ObservableCollection<MedicalRecord> Records { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) ApplyFilter(); }
    }

    public PatientRow? SelectedPatient
    {
        get => _selectedPatient;
        set
        {
            if (!SetProperty(ref _selectedPatient, value)) return;
            OnPropertyChanged(nameof(HasSelection));
            LoadRecords();
        }
    }

    public bool HasSelection => SelectedPatient != null;

    public UpdateInfo? AvailableUpdate
    {
        get => _availableUpdate;
        private set
        {
            if (!SetProperty(ref _availableUpdate, value)) return;
            OnPropertyChanged(nameof(HasUpdate));
            OnPropertyChanged(nameof(UpdateBannerText));
        }
    }

    public bool HasUpdate => AvailableUpdate != null;

    public string UpdateBannerText => AvailableUpdate == null
        ? string.Empty
        : $"Доступна версия {AvailableUpdate.VersionText}";

    public string VersionText => "Версия " + _updateService.CurrentVersionText;

    public MainViewModel(PatientService patientService, MedicalRecordService recordService, UpdateService updateService)
    {
        _patientService = patientService;
        _recordService = recordService;
        _updateService = updateService;
    }

    public void Refresh()
    {
        var selectedId = SelectedPatient?.Id;
        _all.Clear();
        foreach (var patient in _patientService.GetAll())
            _all.Add(new PatientRow(patient, _patientService.GetLatestStatus(patient.Id)));

        ApplyFilter();

        if (selectedId.HasValue)
        {
            SelectedPatient = Patients.FirstOrDefault(x => x.Id == selectedId.Value);
        }
        else
        {
            LoadRecords();
        }
    }

    private void ApplyFilter()
    {
        var query = (SearchText ?? string.Empty).Trim();
        IEnumerable<PatientRow> source = _all;
        if (query.Length > 0)
        {
            source = source.Where(r =>
                r.FullName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                r.PersonalNumber.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        var current = SelectedPatient;
        Patients.Clear();
        foreach (var row in source) Patients.Add(row);

        if (current != null && Patients.All(x => x.Id != current.Id))
            SelectedPatient = null;
    }

    private void LoadRecords()
    {
        Records.Clear();
        if (SelectedPatient == null) return;
        foreach (var record in _recordService.GetByPatient(SelectedPatient.Id))
            Records.Add(record);
    }

    public async Task CheckForUpdatesSilentlyAsync()
    {
        try
        {
            var info = await _updateService.CheckForUpdatesAsync().ConfigureAwait(true);
            if (info != null) AvailableUpdate = info;
        }
        catch
        {
            // тихая фоновая проверка: ошибки не показываем
        }
    }

    public async Task<UpdateInfo?> CheckForUpdatesManualAsync()
    {
        var info = await _updateService.CheckForUpdatesAsync().ConfigureAwait(true);
        if (info != null) AvailableUpdate = info;
        return info;
    }
}
