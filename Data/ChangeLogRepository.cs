using DubIKlen.Models;
using Microsoft.Data.Sqlite;

namespace DubIKlen.Data;

public sealed class ChangeLogRepository
{
    public List<ChangeLog> GetByPatient(int patientId)
    {
        var result = new List<ChangeLog>();
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, PatientId, ChangedAt, ChangeDescription FROM ChangeLogs WHERE PatientId = $patientId ORDER BY ChangedAt DESC, Id DESC;";
        cmd.Parameters.AddWithValue("$patientId", patientId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new ChangeLog
            {
                Id = reader.GetInt32(0),
                PatientId = reader.GetInt32(1),
                ChangedAt = Database.ParseDateTime(reader.GetString(2)),
                ChangeDescription = reader.GetString(3)
            });
        }
        return result;
    }

    public int Insert(ChangeLog entry)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO ChangeLogs (PatientId, ChangedAt, ChangeDescription)
VALUES ($patientId, $changedAt, $changeDescription);
SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$patientId", entry.PatientId);
        cmd.Parameters.AddWithValue("$changedAt", Database.ToDbDateTime(entry.ChangedAt));
        cmd.Parameters.AddWithValue("$changeDescription", entry.ChangeDescription);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
}
