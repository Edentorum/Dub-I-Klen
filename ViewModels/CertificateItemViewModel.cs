using System.Globalization;
using DubIKlen.Models;

namespace DubIKlen.ViewModels;

public sealed class CertificateItemViewModel
{
    public int Id { get; }
    public string Title { get; }
    public DateTime ImportedAt { get; }
    public string ImportedAtText { get; }

    public CertificateItemViewModel(Certificate certificate)
    {
        Id = certificate.Id;
        Title = certificate.Title;
        ImportedAt = certificate.ImportedAt;
        ImportedAtText = certificate.ImportedAt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
    }
}
