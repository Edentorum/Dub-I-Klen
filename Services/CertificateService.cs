using System.IO;
using DubIKlen.Data;
using DubIKlen.Models;

namespace DubIKlen.Services;

public sealed class CertificateService
{
    private readonly CertificateRepository _repo;

    public CertificateService(CertificateRepository repo)
    {
        _repo = repo;
    }

    public List<Certificate> GetByRecord(int recordId) => _repo.GetByRecord(recordId);

    public int Add(int recordId, string title, string sourceFilePath)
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
        return _repo.Insert(cert);
    }

    public byte[]? GetImageData(int id) => _repo.GetImageData(id);

    public void Delete(int id) => _repo.Delete(id);
}
