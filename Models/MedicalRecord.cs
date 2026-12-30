namespace DubIKlen.Models;

public sealed class MedicalRecord
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public DateTime IncidentDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Condition { get; set; } = string.Empty;
    public DateTime? SickUntilDate { get; set; }
    public string Unit { get; set; } = string.Empty;
    public DateTime? TransferDate { get; set; }
    public DateTime CreatedAt { get; set; }
}
