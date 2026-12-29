using System.IO;
using System.Text;
using System.Threading;
using DubIKlen.Data;
using DubIKlen.Models;
using DubIKlen.Services;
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
        _recordService = new MedicalRecordService(_records, _logs);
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
        Unit = "1 взвод",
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
            Description = "Тестовая запись"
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
            Description = "Тест"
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
    public void UpdateService_CurrentVersion_Is_1_0_0()
    {
        var service = new UpdateService();
        Assert.Equal("1.0.0", service.CurrentVersionText);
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
}
