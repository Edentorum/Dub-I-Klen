using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DubIKlen.Data;
using DubIKlen.Models;
using DubIKlen.Services;
using DubIKlen.Views;
using Xunit;

namespace DubIKlen.Tests;

[Collection("Database")]
public sealed class UiSmokeTests
{
    private static void RunOnSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new Exception("UI test failed: " + error.Message, error);
    }

    private static T? FindChild<T>(DependencyObject parent) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typed) return typed;
            var result = FindChild<T>(child);
            if (result != null) return result;
        }
        return null;
    }

    [Fact]
    public void Windows_With_New_Templates_Load_Without_Errors()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), "DubIKlen_Tests", "ui_" + Guid.NewGuid().ToString("N") + ".db");
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        Database.Initialize(dbPath);

        var patients = new PatientRepository();
        var records = new MedicalRecordRepository();
        var logs = new ChangeLogRepository();
        var certificates = new CertificateService(new CertificateRepository(), logs);
        var patientService = new PatientService(patients, records, logs);
        var recordService = new MedicalRecordService(records, logs, patients);

        var patientId = patientService.Create(new Patient
        {
            LastName = "Иванов",
            FirstName = "Иван",
            BirthDate = new DateTime(1990, 1, 1),
            PersonalNumber = "АБ-123456",
            Unit = "ГАДн - Управление",
            Rank = "рядовой",
            Position = "стрелок"
        });
        var recordId = recordService.Create(new MedicalRecord
        {
            PatientId = patientId,
            IncidentDate = DateTime.Today,
            Status = Lookups.StatusDub,
            Condition = Lookups.ConditionLong,
            Unit = "ГАДн - Управление"
        });
        var record = recordService.GetByPatient(patientId).First(r => r.Id == recordId);

        RunOnSta(() =>
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/dub-i-klen;component/Resources/Themes/Light.xaml")
            });
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/dub-i-klen;component/Styles/Styles.xaml")
            });
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/dub-i-klen;component/Styles/Icons.xaml")
            });

            var patientWindow = new PatientEditWindow(patientService, patientService.GetAll()[0]);
            patientWindow.Show();
            patientWindow.UpdateLayout();
            var datePicker = FindChild<DatePicker>(patientWindow);
            Assert.NotNull(datePicker);
            datePicker!.IsDropDownOpen = true;
            patientWindow.UpdateLayout();
            datePicker.IsDropDownOpen = false;
            patientWindow.Close();

            var recordWindow = new RecordEditWindow(patientId, "ГАДн - Управление", record, recordService, certificates);
            recordWindow.Show();
            recordWindow.UpdateLayout();
            var combo = FindChild<ComboBox>(recordWindow);
            Assert.NotNull(combo);
            combo!.IsDropDownOpen = true;
            recordWindow.UpdateLayout();
            combo.IsDropDownOpen = false;
            recordWindow.Close();

            var historyWindow = new HistoryWindow(patientId, "Иванов Иван", logs);
            historyWindow.Show();
            historyWindow.UpdateLayout();
            historyWindow.Close();

            var infoWindow = new InfoWindow("Функционал", "Тестовый текст");
            infoWindow.Show();
            infoWindow.UpdateLayout();
            Assert.Equal("Функционал", infoWindow.Title);
            infoWindow.Close();

            app.Shutdown();
        });
    }
}
