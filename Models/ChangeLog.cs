namespace DubIKlen.Models;

public sealed class ChangeLog
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public DateTime ChangedAt { get; set; }
    public string ChangeDescription { get; set; } = string.Empty;
}
