using DubIKlen.Models;
using Microsoft.Data.Sqlite;

namespace DubIKlen.Data;

public sealed class PatientRepository
{
    private const string SelectColumns =
        "Id, LastName, FirstName, MiddleName, BirthDate, PersonalNumber, Unit, Rank, Position, Phone, Telegram, MaxAccount, CreatedAt, UpdatedAt";

    public List<Patient> GetAll()
    {
        var result = new List<Patient>();
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {SelectColumns} FROM Patients ORDER BY LastName COLLATE NOCASE, FirstName COLLATE NOCASE, MiddleName COLLATE NOCASE;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) result.Add(Map(reader));
        return result;
    }

    public Patient? GetById(int id)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {SelectColumns} FROM Patients WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public int Insert(Patient p)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Patients
(LastName, FirstName, MiddleName, BirthDate, PersonalNumber, Unit, Rank, Position, Phone, Telegram, MaxAccount, CreatedAt, UpdatedAt)
VALUES ($lastName, $firstName, $middleName, $birthDate, $personalNumber, $unit, $rank, $position, $phone, $telegram, $maxAccount, $createdAt, $updatedAt);
SELECT last_insert_rowid();";
        AddCommonParams(cmd, p);
        cmd.Parameters.AddWithValue("$createdAt", Database.ToDbDateTime(p.CreatedAt));
        cmd.Parameters.AddWithValue("$updatedAt", Database.ToDbDateTime(p.UpdatedAt));
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(Patient p)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE Patients SET
LastName = $lastName, FirstName = $firstName, MiddleName = $middleName, BirthDate = $birthDate,
PersonalNumber = $personalNumber, Unit = $unit, Rank = $rank, Position = $position,
Phone = $phone, Telegram = $telegram, MaxAccount = $maxAccount, UpdatedAt = $updatedAt
WHERE Id = $id;";
        AddCommonParams(cmd, p);
        cmd.Parameters.AddWithValue("$updatedAt", Database.ToDbDateTime(p.UpdatedAt));
        cmd.Parameters.AddWithValue("$id", p.Id);
        cmd.ExecuteNonQuery();
    }

    public bool PersonalNumberExists(string personalNumber, int? excludeId = null)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = excludeId.HasValue
            ? "SELECT COUNT(1) FROM Patients WHERE PersonalNumber = $num AND Id <> $id;"
            : "SELECT COUNT(1) FROM Patients WHERE PersonalNumber = $num;";
        cmd.Parameters.AddWithValue("$num", personalNumber);
        if (excludeId.HasValue) cmd.Parameters.AddWithValue("$id", excludeId.Value);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    private static void AddCommonParams(SqliteCommand cmd, Patient p)
    {
        cmd.Parameters.AddWithValue("$lastName", p.LastName);
        cmd.Parameters.AddWithValue("$firstName", p.FirstName);
        cmd.Parameters.AddWithValue("$middleName", p.MiddleName);
        cmd.Parameters.AddWithValue("$birthDate", Database.ToDbDate(p.BirthDate));
        cmd.Parameters.AddWithValue("$personalNumber", p.PersonalNumber);
        cmd.Parameters.AddWithValue("$unit", p.Unit);
        cmd.Parameters.AddWithValue("$rank", p.Rank);
        cmd.Parameters.AddWithValue("$position", p.Position);
        cmd.Parameters.AddWithValue("$phone", p.Phone);
        cmd.Parameters.AddWithValue("$telegram", p.Telegram);
        cmd.Parameters.AddWithValue("$maxAccount", p.MaxAccount);
    }

    private static Patient Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        LastName = r.GetString(1),
        FirstName = r.GetString(2),
        MiddleName = r.GetString(3),
        BirthDate = Database.ParseDate(r.GetString(4)),
        PersonalNumber = r.GetString(5),
        Unit = r.GetString(6),
        Rank = r.GetString(7),
        Position = r.GetString(8),
        Phone = r.GetString(9),
        Telegram = r.GetString(10),
        MaxAccount = r.GetString(11),
        CreatedAt = Database.ParseDateTime(r.GetString(12)),
        UpdatedAt = Database.ParseDateTime(r.GetString(13))
    };
}
