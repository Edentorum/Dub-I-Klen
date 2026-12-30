using System.IO;
using System.Text;
using System.Threading;
using DubIKlen.Data;
using DubIKlen.Models;
using DubIKlen.Services;
using DubIKlen.ViewModels;
using Microsoft.Data.Sqlite;
using Xunit;

namespace DubIKlen.Tests;

[Collection("Database")]
public sealed class CoreTests : IDisposable
{
    private readonly string _dbPath;
    private readonly List<string> _tempFiles = new();
    private readonly PatientRepository _patients;
    private readonly MedicalRecordRepository _records;
    private readonly ChangeLogRepository _logs;
    private readonly CertificateRepository _certificates;
    private readonly PatientService _patientService;
    private readonly MedicalRecordService _recordService;

    public CoreTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), "DubIKlen_Tests", Guid.NewGuid().ToString("N") + ".db");
        Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
        Database.Initialize(_dbPath);
        _patients = new PatientRepository();
        _records = new MedicalRecordRepository();
        _logs = new ChangeLogRepository();
        _certificates = new CertificateRepository();
        _patientService = new PatientService(_patients, _records, _logs);
        _recordService = new MedicalRecordService(_records, _logs, _patients);
    }

    public void Dispose()
    {
        try { File.Delete(_dbPath); } catch { }
        try { File.Delete(_dbPath + ".bak"); } catch { }
        foreach (var path in _tempFiles)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }

    private string NewBackupPath() =>
        Path.Combine(Path.GetTempPath(), "DubIKlen_Tests", Guid.NewGuid().ToString("N") + BackupService.FileExtension);

    private static Patient MakePatient(string number = "АБ-123456") => new()
    {
        LastName = "Иванов",
        FirstName = "Иван",
        MiddleName = "Иванович",
        BirthDate = new DateTime(1990, 1, 1),
        PersonalNumber = number,
        Unit = "ГАДн - Управление",
        Rank = "рядовой",
        Position = "стрелок"
    };

    private MedicalRecord CreateSimpleRecord(int patientId)
    {
        var rec = new MedicalRecord
        {
            PatientId = patientId,
            IncidentDate = new DateTime(2026, 1, 10),
            Status = Lookups.StatusKlen,
            Condition = Lookups.ConditionLong,
            Description = "Тестовая запись",
            Unit = Lookups.PatientUnits[0]
        };
        var id = _recordService.Create(rec);
        return _records.GetById(id)!;
    }

    [Fact]
    public void Patient_Create_Update_ChangeLog()
    {
        var id = _patientService.Create(MakePatient());
        Assert.True(id > 0);
        Assert.Single(_patientService.GetAll());

        var original = _patientService.GetAll()[0];
        var edited = _patientService.GetAll()[0];
        edited.Phone = "+7 900 000-00-00";
        edited.LastName = "Петров";
        _patientService.Update(original, edited);

        var logs = _logs.GetByPatient(id);
        Assert.Equal(2, logs.Count);
        Assert.Contains(logs, l => l.ChangeDescription.Contains("Фамилия: 'Иванов' -> 'Петров'"));
        Assert.Contains(logs, l => l.ChangeDescription.Contains("Телефон: '' -> '+7 900 000-00-00'"));
        Assert.Equal("Петров", _patientService.GetAll()[0].LastName);
    }

    [Theory]
    [InlineData("AB-123456")]
    [InlineData("АБ-12345")]
    [InlineData("АБ123456")]
    [InlineData("АБ-12345A")]
    [InlineData("АБ-1234567")]
    public void Patient_InvalidPersonalNumber_Throws(string number)
    {
        Assert.Throws<ValidationException>(() => _patientService.Create(MakePatient(number)));
    }

    [Fact]
    public void Patient_DuplicatePersonalNumber_Throws()
    {
        _patientService.Create(MakePatient());
        var second = MakePatient();
        second.LastName = "Петров";
        Assert.Throws<ValidationException>(() => _patientService.Create(second));
    }

    [Fact]
    public void Patient_RequiredFields_Validation()
    {
        var p = MakePatient();
        p.Unit = "";
        Assert.Throws<ValidationException>(() => _patientService.Create(p));

        var p2 = MakePatient("ВГ-654321");
        p2.Position = "";
        Assert.Throws<ValidationException>(() => _patientService.Create(p2));

        var p3 = MakePatient("ДЕ-111111");
        p3.BirthDate = DateTime.Today.AddDays(1);
        Assert.Throws<ValidationException>(() => _patientService.Create(p3));
    }

    [Fact]
    public void Record_SickUntil_And_StatusUpdate_ChangeLog()
    {
        var patientId = _patientService.Create(MakePatient());
        Assert.Equal("—", _patientService.GetLatestStatus(patientId));

        var bad = new MedicalRecord
        {
            PatientId = patientId,
            IncidentDate = new DateTime(2026, 1, 10),
            Status = Lookups.StatusDub,
            Condition = Lookups.ConditionSickUntil
        };
        Assert.Throws<ValidationException>(() => _recordService.Create(bad));

        var rec = new MedicalRecord
        {
            PatientId = patientId,
            IncidentDate = new DateTime(2026, 1, 10),
            Status = Lookups.StatusDub,
            Condition = Lookups.ConditionSickUntil,
            SickUntilDate = new DateTime(2026, 2, 1),
            Description = "Тест",
            Unit = Lookups.PatientUnits[0]
        };
        var recId = _recordService.Create(rec);
        Assert.True(recId > 0);
        Assert.Equal(Lookups.StatusDub, _patientService.GetLatestStatus(patientId));

        var original = _records.GetById(recId)!;
        var edited = _records.GetById(recId)!;
        edited.Status = Lookups.StatusSpisan;
        edited.Condition = Lookups.ConditionLong;
        edited.SickUntilDate = null;
        _recordService.Update(original, edited);

        Assert.Equal(Lookups.StatusSpisan, _patientService.GetLatestStatus(patientId));
        var logs = _logs.GetByPatient(patientId);
        Assert.Contains(logs, l => l.ChangeDescription.Contains("Статус: 'Дуб' -> 'Списан'"));
        Assert.Contains(logs, l => l.ChangeDescription.Contains("Состояние: 'Болеет до даты' -> 'Длительно'"));
    }

    [Fact]
    public void Certificate_Repository_Insert_Get_Delete()
    {
        var patientId = _patientService.Create(MakePatient());
        var rec = CreateSimpleRecord(patientId);

        var certId = _certificates.Insert(new Certificate
        {
            RecordId = rec.Id,
            Title = "Справка №1",
            ImageData = new byte[] { 1, 2, 3, 4, 5 },
            ImportedAt = DateTime.Now
        });

        var list = _certificates.GetByRecord(rec.Id);
        Assert.Single(list);
        Assert.Equal("Справка №1", list[0].Title);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5 }, _certificates.GetImageData(certId));

        _certificates.Delete(certId);
        Assert.Empty(_certificates.GetByRecord(rec.Id));
    }

    [Fact]
    public void ImageService_CompressToJpeg_Works()
    {
        byte[]? jpeg = null;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var pixels = new byte[64 * 64 * 4];
                for (var i = 0; i < pixels.Length; i++) pixels[i] = 128;
                var bmp = System.Windows.Media.Imaging.BitmapSource.Create(64, 64, 96, 96,
                    System.Windows.Media.PixelFormats.Bgra32, null, pixels, 64 * 4);
                var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                using var ms = new MemoryStream();
                encoder.Save(ms);
                jpeg = ImageService.CompressToJpeg(ms.ToArray());
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(error);
        Assert.NotNull(jpeg);
        Assert.True(jpeg!.Length > 2);
        Assert.Equal(0xFF, jpeg[0]);
        Assert.Equal(0xD8, jpeg[1]);
    }

    [Fact]
    public void CertificateService_Add_And_Delete_WriteChangeLog()
    {
        var patientId = _patientService.Create(MakePatient());
        var rec = CreateSimpleRecord(patientId);
        var service = new CertificateService(_certificates, _logs);

        var pngPath = Path.Combine(Path.GetTempPath(), "DubIKlen_Tests", Guid.NewGuid().ToString("N") + ".png");
        byte[]? png = null;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var pixels = new byte[32 * 32 * 4];
                for (var i = 0; i < pixels.Length; i++) pixels[i] = 128;
                var bmp = System.Windows.Media.Imaging.BitmapSource.Create(32, 32, 96, 96,
                    System.Windows.Media.PixelFormats.Bgra32, null, pixels, 32 * 4);
                var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                using var ms = new MemoryStream();
                encoder.Save(ms);
                png = ms.ToArray();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(error);
        Assert.NotNull(png);
        File.WriteAllBytes(pngPath, png!);

        try
        {
            var certId = service.Add(patientId, rec.Id, "Справка №1", pngPath);
            Assert.True(certId > 0);
            var logsAfterAdd = _logs.GetByPatient(patientId);
            Assert.Contains(logsAfterAdd, l => l.ChangeDescription.Contains("Добавлена справка «Справка №1»"));

            service.Delete(patientId, certId);
            var logsAfterDelete = _logs.GetByPatient(patientId);
            Assert.Contains(logsAfterDelete, l => l.ChangeDescription.Contains("Удалена справка «Справка №1»"));
            Assert.Empty(_certificates.GetByRecord(rec.Id));
        }
        finally
        {
            try { File.Delete(pngPath); } catch { }
        }
    }

    [Fact]
    public void UpdateService_CurrentVersion_Is_1_1_0()
    {
        var service = new UpdateService();
        Assert.Equal("1.1.0", service.CurrentVersionText);
    }

    [Fact]
    public void BackupService_Export_CreatesEncryptedFile_WithMagicHeader()
    {
        _patientService.Create(MakePatient());
        var dest = NewBackupPath();
        _tempFiles.Add(dest);

        var service = new BackupService();
        service.Export(dest);

        Assert.True(File.Exists(dest));
        var bytes = File.ReadAllBytes(dest);
        Assert.True(bytes.Length > 7);

        // Первые 7 байт — ASCII "DKBAK2\0".
        var magic = Encoding.ASCII.GetBytes("DKBAK2\0");
        Assert.Equal(7, magic.Length);
        Assert.Equal(magic, bytes.Take(7).ToArray());

        // Данные зашифрованы: файл не начинается с заголовка SQLite.
        var sqliteHeader = Encoding.ASCII.GetBytes("SQLite format 3");
        Assert.False(bytes.Length >= sqliteHeader.Length &&
                     bytes.Take(sqliteHeader.Length).SequenceEqual(sqliteHeader));
    }

    [Fact]
    public void BackupService_ExportImport_RestoresDatabase()
    {
        _patientService.Create(MakePatient("АБ-123456"));
        var dest = NewBackupPath();
        _tempFiles.Add(dest);
        var service = new BackupService();

        service.Export(dest);

        var second = MakePatient("ВГ-654321");
        second.LastName = "Петров";
        _patientService.Create(second);
        Assert.Equal(2, _patientService.GetAll().Count);

        service.Import(dest);

        var restored = _patientService.GetAll();
        var single = Assert.Single(restored);
        Assert.Equal("АБ-123456", single.PersonalNumber);
        Assert.Equal("Иванов", single.LastName);
    }

    [Fact]
    public void BackupService_Import_ForeignFile_ThrowsAndKeepsCurrentDatabase()
    {
        _patientService.Create(MakePatient("АБ-123456"));
        var dest = NewBackupPath();
        _tempFiles.Add(dest);
        var service = new BackupService();
        service.Export(dest);

        var second = MakePatient("ВГ-654321");
        second.LastName = "Петров";
        _patientService.Create(second);
        Assert.Equal(2, _patientService.GetAll().Count);
        SqliteConnection.ClearAllPools();
        var dbBefore = File.ReadAllBytes(_dbPath);

        // Обычный текстовый файл — не наш архив.
        var foreignPath = NewBackupPath();
        _tempFiles.Add(foreignPath);
        File.WriteAllText(foreignPath, "Это не архив базы.");
        Assert.Throws<ValidationException>(() => service.Import(foreignPath));

        SqliteConnection.ClearAllPools();
        Assert.Equal(dbBefore, File.ReadAllBytes(_dbPath));
        var after = _patientService.GetAll();
        Assert.Equal(2, after.Count);
        Assert.Contains(after, p => p.PersonalNumber == "АБ-123456");
        Assert.Contains(after, p => p.PersonalNumber == "ВГ-654321");
    }

    [Fact]
    public void BackupService_Import_CorruptedOrTruncatedFile_ThrowsAndKeepsCurrentDatabase()
    {
        _patientService.Create(MakePatient("АБ-123456"));
        var dest = NewBackupPath();
        _tempFiles.Add(dest);
        var service = new BackupService();
        service.Export(dest);

        var second = MakePatient("ВГ-654321");
        second.LastName = "Петров";
        _patientService.Create(second);
        Assert.Equal(2, _patientService.GetAll().Count);
        SqliteConnection.ClearAllPools();
        var dbBefore = File.ReadAllBytes(_dbPath);

        // 1) Испорчен байт в середине шифротекста.
        var corrupted = File.ReadAllBytes(dest);
        corrupted[corrupted.Length / 2] ^= 0xFF;
        var corruptedPath = NewBackupPath();
        _tempFiles.Add(corruptedPath);
        File.WriteAllBytes(corruptedPath, corrupted);
        Assert.Throws<ValidationException>(() => service.Import(corruptedPath));

        // 2) Файл обрезан (оставлена только часть шифротекста).
        var truncated = corrupted.Take(40).ToArray();
        var truncatedPath = NewBackupPath();
        _tempFiles.Add(truncatedPath);
        File.WriteAllBytes(truncatedPath, truncated);
        Assert.Throws<ValidationException>(() => service.Import(truncatedPath));

        SqliteConnection.ClearAllPools();
        Assert.Equal(dbBefore, File.ReadAllBytes(_dbPath));
        var after = _patientService.GetAll();
        Assert.Equal(2, after.Count);
    }

    [Fact]
    public void Lookups_Units_Lists_Are_Correct()
    {
        Assert.Equal(new[]
        {
            "ГАДн - Управление", "ГАДн - 1ГАБ", "ГАДн - 2ГАБ", "ГАДн - 3ГАБ", "ГАДн - ВУД", "ГАДн - ВОД"
        }, Lookups.PatientUnits);
        Assert.Equal(7, Lookups.RecordUnits.Length);
        Assert.Equal(Lookups.PatientUnits, Lookups.RecordUnits.Take(6).ToArray());
        Assert.Equal("Рез.Бат.", Lookups.RecordUnits[6]);
    }

    [Fact]
    public void Patient_Unit_MustBeFromFixedList()
    {
        var p = MakePatient();
        p.Unit = "1 взвод";
        Assert.Throws<ValidationException>(() => _patientService.Create(p));
    }

    [Fact]
    public void Record_UnitChange_RequiresTransferDate_AndLogsChanges()
    {
        var patientId = _patientService.Create(MakePatient()); // карточка: ГАДн - Управление
        var rec = new MedicalRecord
        {
            PatientId = patientId,
            IncidentDate = new DateTime(2026, 1, 10),
            Status = Lookups.StatusDub,
            Condition = Lookups.ConditionLong,
            Unit = "ГАДн - 2ГАБ"
        };
        // подразделение в записи отличается от карточки, а даты перевода нет — ошибка
        Assert.Throws<ValidationException>(() => _recordService.Create(rec));

        rec.TransferDate = new DateTime(2026, 2, 1);
        var id = _recordService.Create(rec);
        var saved = _records.GetById(id)!;
        Assert.Equal("ГАДн - 2ГАБ", saved.Unit);
        Assert.Equal(new DateTime(2026, 2, 1), saved.TransferDate);

        // правка: подразделение вернули как в карточке → дата перевода очищается
        var original = _records.GetById(id)!;
        var edited = _records.GetById(id)!;
        edited.Unit = Lookups.PatientUnits[0];
        edited.TransferDate = new DateTime(2026, 2, 5);
        _recordService.Update(original, edited);
        var after = _records.GetById(id)!;
        Assert.Equal("ГАДн - Управление", after.Unit);
        Assert.Null(after.TransferDate);
        var logs = _logs.GetByPatient(patientId);
        Assert.Contains(logs, l => l.ChangeDescription.Contains("Подразделение: 'ГАДн - 2ГАБ' -> 'ГАДн - Управление'"));
        Assert.Contains(logs, l => l.ChangeDescription.Contains("Дата перевода: '01.02.2026' -> ''"));

        // правка обратно на другое подразделение с датой
        var original2 = _records.GetById(id)!;
        var edited2 = _records.GetById(id)!;
        edited2.Unit = "Рез.Бат.";
        edited2.TransferDate = new DateTime(2026, 3, 1);
        _recordService.Update(original2, edited2);
        var after2 = _records.GetById(id)!;
        Assert.Equal("Рез.Бат.", after2.Unit);
        Assert.Equal(new DateTime(2026, 3, 1), after2.TransferDate);
        var logs2 = _logs.GetByPatient(patientId);
        Assert.Contains(logs2, l => l.ChangeDescription.Contains("Подразделение: 'ГАДн - Управление' -> 'Рез.Бат.'"));
        Assert.Contains(logs2, l => l.ChangeDescription.Contains("Дата перевода: '' -> '01.03.2026'"));
    }

    [Fact]
    public void Record_Unit_MustBeFromRecordList()
    {
        var patientId = _patientService.Create(MakePatient());
        var rec = new MedicalRecord
        {
            PatientId = patientId,
            IncidentDate = new DateTime(2026, 1, 10),
            Status = Lookups.StatusDub,
            Condition = Lookups.ConditionLong,
            Unit = "Другое подразделение"
        };
        Assert.Throws<ValidationException>(() => _recordService.Create(rec));
    }

    [Fact]
    public void RecordEditViewModel_TransferDate_Enabled_Only_WhenUnitDiffers()
    {
        var patientId = _patientService.Create(MakePatient()); // карточка: ГАДн - Управление
        var certs = new CertificateService(_certificates, _logs);
        var vm = new RecordEditViewModel(patientId, Lookups.PatientUnits[0], null, _recordService, certs);

        Assert.Equal(Lookups.PatientUnits[0], vm.Unit);
        Assert.False(vm.IsTransferDateEnabled);
        Assert.False(vm.IsUnitChanged);

        vm.Unit = "ГАДн - 2ГАБ";
        Assert.True(vm.IsTransferDateEnabled);
        Assert.True(vm.IsUnitChanged);
        vm.TransferDate = new DateTime(2026, 2, 1);
        Assert.Equal(new DateTime(2026, 2, 1), vm.TransferDate);

        vm.Unit = Lookups.PatientUnits[0];
        Assert.False(vm.IsTransferDateEnabled);
        Assert.Null(vm.TransferDate);
    }

    [Fact]
    public void Database_Initialize_MigratesOldRecords_WithoutUnitColumns()
    {
        var oldDbPath = Path.Combine(Path.GetTempPath(), "DubIKlen_Tests", "mig_" + Guid.NewGuid().ToString("N") + ".db");
        _tempFiles.Add(oldDbPath);
        using (var conn = new SqliteConnection($"Data Source={oldDbPath}"))
        {
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
CREATE TABLE Patients (
    Id INTEGER PRIMARY KEY AUTOINCREMENT, LastName TEXT NOT NULL, FirstName TEXT NOT NULL, MiddleName TEXT NOT NULL DEFAULT '',
    BirthDate TEXT NOT NULL, PersonalNumber TEXT NOT NULL UNIQUE, Unit TEXT NOT NULL, Rank TEXT NOT NULL, Position TEXT NOT NULL,
    Phone TEXT NOT NULL DEFAULT '', Telegram TEXT NOT NULL DEFAULT '', MaxAccount TEXT NOT NULL DEFAULT '',
    CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE MedicalRecords (
    Id INTEGER PRIMARY KEY AUTOINCREMENT, PatientId INTEGER NOT NULL, IncidentDate TEXT NOT NULL, Description TEXT NOT NULL DEFAULT '',
    Status TEXT NOT NULL, Condition TEXT NOT NULL, SickUntilDate TEXT NULL, CreatedAt TEXT NOT NULL);
INSERT INTO Patients (LastName, FirstName, MiddleName, BirthDate, PersonalNumber, Unit, Rank, Position, Phone, Telegram, MaxAccount, CreatedAt, UpdatedAt)
VALUES ('Иванов','Иван','','1990-01-01','АБ-123456','ГАДн - 1ГАБ','рядовой','стрелок','','','','2026-01-01 10:00:00','2026-01-01 10:00:00');
INSERT INTO MedicalRecords (PatientId, IncidentDate, Description, Status, Condition, SickUntilDate, CreatedAt)
VALUES (1,'2026-01-10','Старая запись','Дуб','Длительно',NULL,'2026-01-10 10:00:00');";
            cmd.ExecuteNonQuery();
        }
        SqliteConnection.ClearAllPools();

        try
        {
            Database.Initialize(oldDbPath);
            var repo = new MedicalRecordRepository();
            var rec = Assert.Single(repo.GetByPatient(1));
            Assert.Equal("ГАДн - 1ГАБ", rec.Unit);
            Assert.Null(rec.TransferDate);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Database.Initialize(_dbPath);
        }
    }
}
