using DubIKlen.Models;
using Microsoft.Data.Sqlite;

namespace DubIKlen.Data;

public sealed class CertificateRepository
{
    public List<Certificate> GetByRecord(int recordId)
    {
        var result = new List<Certificate>();
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, RecordId, Title, ImportedAt FROM Certificates WHERE RecordId = $recordId ORDER BY ImportedAt, Id;";
        cmd.Parameters.AddWithValue("$recordId", recordId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Certificate
            {
                Id = reader.GetInt32(0),
                RecordId = reader.GetInt32(1),
                Title = reader.GetString(2),
                ImportedAt = Database.ParseDateTime(reader.GetString(3))
            });
        }
        return result;
    }

    public Certificate? GetById(int id)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, RecordId, Title, ImportedAt FROM Certificates WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;
        return new Certificate
        {
            Id = reader.GetInt32(0),
            RecordId = reader.GetInt32(1),
            Title = reader.GetString(2),
            ImportedAt = Database.ParseDateTime(reader.GetString(3))
        };
    }

    public byte[]? GetImageData(int id)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT ImageData FROM Certificates WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read() || reader.IsDBNull(0)) return null;
        return (byte[])reader.GetValue(0);
    }

    public int Insert(Certificate c)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Certificates (RecordId, Title, ImageData, ImportedAt)
VALUES ($recordId, $title, $imageData, $importedAt);
SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$recordId", c.RecordId);
        cmd.Parameters.AddWithValue("$title", c.Title);
        cmd.Parameters.AddWithValue("$imageData", c.ImageData);
        cmd.Parameters.AddWithValue("$importedAt", Database.ToDbDateTime(c.ImportedAt));
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Delete(int id)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Certificates WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}
