using System.IO;
using DubIKlen.Data;
using DubIKlen.Models;

namespace DubIKlen.Services;

public sealed class CertificateService
{
    private readonly CertificateRepository _repo;
    private readonly ChangeLogRepository _logs;

    public CertificateService(CertificateRepository repo, ChangeLogRepository logs)
    {
        _repo = repo;
        _logs = logs;
    }

    public List<Certificate> GetByRecord(int recordId) => _repo.GetByRecord(recordId);

    public int Add(int patientId, int recordId, string title, string sourceFilePath)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
            throw new ValidationException("Файл справки не найден.");

        var ext = Path.GetExtension(sourceFilePath).ToLowerInvariant();
        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
            throw new ValidationException("Поддерживаются только файлы JPG и PNG.");

        if (string.IsNullOrWhiteSpace(title))
            title = Path.GetFileNameWithoutExtension(sourceFilePath);

        byte[] compressed;
        try
        {
            var sourceBytes = File.ReadAllBytes(sourceFilePath);
            compressed = ImageService.CompressToJpeg(sourceBytes);
        }
        catch (ValidationException)
        {
            throw;
        }
        catch
        {
            throw new ValidationException("Не удалось прочитать изображение.");
        }

        var cert = new Certificate
        {
            RecordId = recordId,
            Title = title.Trim(),
            ImageData = compressed,
            ImportedAt = DateTime.Now
        };
        var id = _repo.Insert(cert);
        _logs.Insert(new ChangeLog
        {
            PatientId = patientId,
            ChangedAt = DateTime.Now,
            ChangeDescription = $"Добавлена справка «{cert.Title}»"
        });
        return id;
    }

    public byte[]? GetImageData(int id) => _repo.GetImageData(id);

    public void Delete(int patientId, int certificateId)
    {
        var cert = _repo.GetById(certificateId);
        _repo.Delete(certificateId);
        if (cert == null) return;

        _logs.Insert(new ChangeLog
        {
            PatientId = patientId,
            ChangedAt = DateTime.Now,
            ChangeDescription = $"Удалена справка «{cert.Title}»"
        });
    }
}
