using DubIKlen.Models;
using Microsoft.Data.Sqlite;

namespace DubIKlen.Data;

public sealed class MedicalRecordRepository
{
    private const string SelectColumns =
        "Id, PatientId, IncidentDate, Description, Status, Condition, SickUntilDate, CreatedAt, Unit, TransferDate";

    public List<MedicalRecord> GetByPatient(int patientId)
    {
        var result = new List<MedicalRecord>();
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {SelectColumns} FROM MedicalRecords WHERE PatientId = $patientId ORDER BY IncidentDate DESC, Id DESC;";
        cmd.Parameters.AddWithValue("$patientId", patientId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) result.Add(Map(reader));
        return result;
    }

    public MedicalRecord? GetById(int id)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT {SelectColumns} FROM MedicalRecords WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public int Insert(MedicalRecord r)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO MedicalRecords (PatientId, IncidentDate, Description, Status, Condition, SickUntilDate, Unit, TransferDate, CreatedAt)
VALUES ($patientId, $incidentDate, $description, $status, $condition, $sickUntilDate, $unit, $transferDate, $createdAt);
SELECT last_insert_rowid();";
        AddParams(cmd, r);
        cmd.Parameters.AddWithValue("$createdAt", Database.ToDbDateTime(r.CreatedAt));
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(MedicalRecord r)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE MedicalRecords SET
IncidentDate = $incidentDate, Description = $description, Status = $status,
Condition = $condition, SickUntilDate = $sickUntilDate, Unit = $unit, TransferDate = $transferDate
WHERE Id = $id;";
        AddParams(cmd, r);
        cmd.Parameters.AddWithValue("$id", r.Id);
        cmd.ExecuteNonQuery();
    }

    private static void AddParams(SqliteCommand cmd, MedicalRecord r)
    {
        cmd.Parameters.AddWithValue("$patientId", r.PatientId);
        cmd.Parameters.AddWithValue("$incidentDate", Database.ToDbDate(r.IncidentDate));
        cmd.Parameters.AddWithValue("$description", r.Description);
        cmd.Parameters.AddWithValue("$status", r.Status);
        cmd.Parameters.AddWithValue("$condition", r.Condition);
        cmd.Parameters.AddWithValue("$sickUntilDate", r.SickUntilDate.HasValue ? (object)Database.ToDbDate(r.SickUntilDate.Value) : DBNull.Value);
        cmd.Parameters.AddWithValue("$unit", r.Unit ?? string.Empty);
        cmd.Parameters.AddWithValue("$transferDate", r.TransferDate.HasValue ? (object)Database.ToDbDate(r.TransferDate.Value) : DBNull.Value);
    }

    private static MedicalRecord Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        PatientId = r.GetInt32(1),
        IncidentDate = Database.ParseDate(r.GetString(2)),
        Description = r.GetString(3),
        Status = r.GetString(4),
        Condition = r.GetString(5),
        SickUntilDate = r.IsDBNull(6) ? null : Database.ParseDate(r.GetString(6)),
        CreatedAt = Database.ParseDateTime(r.GetString(7)),
        Unit = r.IsDBNull(8) ? string.Empty : r.GetString(8),
        TransferDate = r.IsDBNull(9) ? null : Database.ParseDate(r.GetString(9))
    };
}
