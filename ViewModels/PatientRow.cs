using DubIKlen.Models;

namespace DubIKlen.ViewModels;

public sealed class PatientRow
{
    public Patient Patient { get; }
    public string LatestStatus { get; }

    public PatientRow(Patient patient, string latestStatus)
    {
        Patient = patient;
        LatestStatus = latestStatus;
    }

    public int Id => Patient.Id;
    public string LastName => Patient.LastName;
    public string FirstName => Patient.FirstName;
    public string MiddleName => Patient.MiddleName;
    public string FullName => Patient.FullName;
    public string PersonalNumber => Patient.PersonalNumber;
    public string Unit => Patient.Unit;
    public string Rank => Patient.Rank;
    public string Position => Patient.Position;
    public string Phone => Patient.Phone;
    public string Telegram => Patient.Telegram;
    public string MaxAccount => Patient.MaxAccount;
    public DateTime BirthDate => Patient.BirthDate;
    public DateTime CreatedAt => Patient.CreatedAt;
    public DateTime UpdatedAt => Patient.UpdatedAt;
}
