using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using DubIKlen.Data;
using DubIKlen.Models;
using DubIKlen.Services;
using DubIKlen.ViewModels;
using DubIKlen.Views;

namespace DubIKlen;

public partial class MainWindow : Window
{
    private readonly SettingsRepository _settings;
    private readonly PatientService _patientService;
    private readonly MedicalRecordService _recordService;
    private readonly ChangeLogRepository _changeLogs;
    private readonly CertificateService _certificateService;
    private readonly UpdateService _updateService;
    private readonly MainViewModel _vm;

    public MainWindow()
    {
        InitializeComponent();

        var patientRepo = new PatientRepository();
        var recordRepo = new MedicalRecordRepository();
        _changeLogs = new ChangeLogRepository();
        _certificateService = new CertificateService(new CertificateRepository(), _changeLogs);
        _patientService = new PatientService(patientRepo, recordRepo, _changeLogs);
        _recordService = new MedicalRecordService(recordRepo, _changeLogs);
        _updateService = new UpdateService();
        _settings = new SettingsRepository();
        _vm = new MainViewModel(_patientService, _recordService, _updateService);
        DataContext = _vm;

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        RestoreWindowState();
        _vm.Refresh();
        await _vm.CheckForUpdatesSilentlyAsync();
    }

    private void RestoreWindowState()
    {
        try
        {
            var state = _settings.Get("WindowState");
            if (string.IsNullOrEmpty(state))
            {
                WindowState = WindowState.Maximized;
                return;
            }
            if (string.Equals(state, "Maximized", StringComparison.OrdinalIgnoreCase))
            {
                WindowState = WindowState.Maximized;
                return;
            }
            if (TryGetDouble("WindowLeft", out var left) && TryGetDouble("WindowTop", out var top) &&
                TryGetDouble("WindowWidth", out var width) && TryGetDouble("WindowHeight", out var height) &&
                width >= 400 && height >= 300)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = left;
                Top = top;
                Width = width;
                Height = height;
                WindowState = WindowState.Normal;
            }
        }
        catch
        {
            // ignore
        }
    }

    private bool TryGetDouble(string key, out double value)
    {
        value = 0;
        var raw = _settings.Get(key);
        return !string.IsNullOrEmpty(raw) &&
               double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        try
        {
            if (WindowState == WindowState.Maximized)
            {
                _settings.Set("WindowState", "Maximized");
            }
            else
            {
                _settings.Set("WindowState", "Normal");
                _settings.Set("WindowLeft", Left.ToString(CultureInfo.InvariantCulture));
                _settings.Set("WindowTop", Top.ToString(CultureInfo.InvariantCulture));
                _settings.Set("WindowWidth", Width.ToString(CultureInfo.InvariantCulture));
                _settings.Set("WindowHeight", Height.ToString(CultureInfo.InvariantCulture));
            }
        }
        catch
        {
            // ignore
        }
    }

    private void AddPatientButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new PatientEditWindow(_patientService, null) { Owner = this };
        if (window.ShowDialog() == true)
        {
            _vm.Refresh();
            if (window.SavedPatientId.HasValue) SelectPatient(window.SavedPatientId.Value);
        }
    }

    private void EditPatientButton_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.SelectedPatient == null) return;
        var window = new PatientEditWindow(_patientService, _vm.SelectedPatient.Patient) { Owner = this };
        if (window.ShowDialog() == true) _vm.Refresh();
    }

    private void PatientsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_vm.SelectedPatient != null) EditPatientButton_Click(sender, e);
    }

    private void SelectPatient(int id)
    {
        var row = _vm.Patients.FirstOrDefault(x => x.Id == id);
        if (row == null) return;
        _vm.SelectedPatient = row;
        PatientsGrid.ScrollIntoView(row);
    }

    private void HistoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.SelectedPatient == null) return;
        var window = new HistoryWindow(_vm.SelectedPatient.Id, _vm.SelectedPatient.FullName, _changeLogs) { Owner = this };
        window.ShowDialog();
    }

    private void AddRecordButton_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.SelectedPatient == null) return;
        var window = new RecordEditWindow(_vm.SelectedPatient.Id, null, _recordService, _certificateService) { Owner = this };
        if (window.ShowDialog() == true) _vm.Refresh();
    }

    private void EditRecordButton_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.SelectedPatient == null) return;
        if (RecordsGrid.SelectedItem is not MedicalRecord record)
        {
            MessageBox.Show(this, "Выберите запись в таблице.", "Записи", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var window = new RecordEditWindow(_vm.SelectedPatient.Id, record, _recordService, _certificateService) { Owner = this };
        if (window.ShowDialog() == true) _vm.Refresh();
    }

    private void CertificatesButton_Click(object sender, RoutedEventArgs e) => EditRecordButton_Click(sender, e);

    private void RecordsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (RecordsGrid.SelectedItem is MedicalRecord) EditRecordButton_Click(sender, e);
    }

    private async void CheckUpdatesMenuItem_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var info = await _vm.CheckForUpdatesManualAsync();
            if (info == null)
            {
                MessageBox.Show(this, "Установлена последняя версия.", "Проверка обновлений",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            OpenUpdateWindow(info);
        }
        catch
        {
            MessageBox.Show(this, "Не удалось проверить обновления. Проверьте подключение к интернету.",
                "Проверка обновлений", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void UpdateBannerButton_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.AvailableUpdate == null) return;
        OpenUpdateWindow(_vm.AvailableUpdate);
    }

    private void OpenUpdateWindow(UpdateInfo info)
    {
        var window = new UpdateWindow(_updateService, info) { Owner = this };
        window.ShowDialog();
    }
}
