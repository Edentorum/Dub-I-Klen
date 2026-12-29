using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;

namespace DubIKlen.Data;

public static class Database
{
    public static string DbPath { get; private set; } = string.Empty;
    public static bool IsInitialized { get; private set; }

    private const string Schema = @"
CREATE TABLE IF NOT EXISTS Patients (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    LastName TEXT NOT NULL,
    FirstName TEXT NOT NULL,
    MiddleName TEXT NOT NULL DEFAULT '',
    BirthDate TEXT NOT NULL,
    PersonalNumber TEXT NOT NULL UNIQUE,
    Unit TEXT NOT NULL,
    Rank TEXT NOT NULL,
    Position TEXT NOT NULL,
    Phone TEXT NOT NULL DEFAULT '',
    Telegram TEXT NOT NULL DEFAULT '',
    MaxAccount TEXT NOT NULL DEFAULT '',
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS MedicalRecords (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PatientId INTEGER NOT NULL REFERENCES Patients(Id) ON DELETE RESTRICT,
    IncidentDate TEXT NOT NULL,
    Description TEXT NOT NULL DEFAULT '',
    Status TEXT NOT NULL,
    Condition TEXT NOT NULL,
    SickUntilDate TEXT NULL,
    CreatedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS ChangeLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PatientId INTEGER NOT NULL REFERENCES Patients(Id) ON DELETE RESTRICT,
    ChangedAt TEXT NOT NULL,
    ChangeDescription TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Certificates (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RecordId INTEGER NOT NULL REFERENCES MedicalRecords(Id) ON DELETE RESTRICT,
    Title TEXT NOT NULL,
    ImageData BLOB NOT NULL,
    ImportedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Settings (
    Key TEXT PRIMARY KEY,
    Value TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS IX_Patients_LastName ON Patients(LastName);
CREATE INDEX IF NOT EXISTS IX_MedicalRecords_PatientId ON MedicalRecords(PatientId);
CREATE INDEX IF NOT EXISTS IX_ChangeLogs_PatientId ON ChangeLogs(PatientId);
CREATE INDEX IF NOT EXISTS IX_Certificates_RecordId ON Certificates(RecordId);
";

    public static void Initialize(string dbPath)
    {
        DbPath = dbPath;
        var dir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = Schema;
        cmd.ExecuteNonQuery();
        IsInitialized = true;
    }

    public static SqliteConnection OpenConnection()
    {
        if (string.IsNullOrEmpty(DbPath))
            throw new InvalidOperationException("База данных не инициализирована.");

        var conn = new SqliteConnection($"Data Source={DbPath}");
        conn.Open();
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return conn;
    }

    public static string ToDbDate(DateTime value) =>
        value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string ToDbDateTime(DateTime value) =>
        value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    public static DateTime ParseDate(string value) =>
        DateTime.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static DateTime ParseDateTime(string value) =>
        DateTime.ParseExact(value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
