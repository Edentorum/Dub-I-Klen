using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using DubIKlen.Data;
using Microsoft.Data.Sqlite;

namespace DubIKlen.Services;

/// <summary>
/// Сохранение базы данных в зашифрованный сжатый файл и восстановление из него.
/// Формат файла: ASCII "DKBAK1\0" (7 байт) + соль (16) + nonce (12) + тег (16) + шифротекст.
/// </summary>
public sealed class BackupService
{
    public const string FileExtension = ".dkbak";

    private const string PasswordRequiredMessage = "Введите пароль.";
    private const string BadBackupMessage = "Неверный пароль или повреждённый файл.";
    private const string NotOurDatabaseMessage = "Файл не является базой данных «Дуб и Клён» или повреждён.";

    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("DKBAK1\0");
    private static readonly byte[] SqliteHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");

    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private const int Pbkdf2Iterations = 100000;
    private const int HeaderSize = 7 + SaltSize + NonceSize + TagSize;

    private static readonly string[] RequiredTables =
    {
        "Patients", "MedicalRecords", "ChangeLogs", "Certificates", "Settings"
    };

    /// <summary>
    /// Сохраняет текущую базу данных в файл: VACUUM, сжатие Brotli, шифрование AES-256-GCM.
    /// </summary>
    public void Export(string destinationPath, string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ValidationException(PasswordRequiredMessage);
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ValidationException("Укажите путь для сохранения файла.");

        // Уменьшаем размер БД перед копированием.
        using (var conn = Database.OpenConnection())
        {
            using var vacuum = conn.CreateCommand();
            vacuum.CommandText = "VACUUM;";
            vacuum.ExecuteNonQuery();
        }
        // Освобождаем файловые дескрипторы пула, чтобы прочитать файл без конфликта.
        SqliteConnection.ClearAllPools();

        byte[] dbBytes;
        try
        {
            dbBytes = File.ReadAllBytes(Database.DbPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ValidationException("Не удалось прочитать файл базы данных.");
        }

        // Сжатие Brotli с максимальной степенью.
        byte[] compressed;
        using (var compressedStream = new MemoryStream())
        {
            using (var brotli = new BrotliStream(compressedStream, CompressionLevel.SmallestSize, leaveOpen: true))
            {
                brotli.Write(dbBytes, 0, dbBytes.Length);
            }
            compressed = compressedStream.ToArray();
        }

        // Шифрование AES-256-GCM.
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, KeySize);
        var ciphertext = new byte[compressed.Length];
        var tag = new byte[TagSize];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, compressed, ciphertext, tag, ReadOnlySpan<byte>.Empty);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        try
        {
            using var fs = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
            fs.Write(Magic, 0, Magic.Length);
            fs.Write(salt, 0, salt.Length);
            fs.Write(nonce, 0, nonce.Length);
            fs.Write(tag, 0, tag.Length);
            fs.Write(ciphertext, 0, ciphertext.Length);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new ValidationException("Не удалось сохранить файл резервной копии по указанному пути.");
        }
    }

    /// <summary>
    /// Восстанавливает базу данных из файла резервной копии. Текущая БД сохраняется в .bak.
    /// </summary>
    public void Import(string sourcePath, string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ValidationException(PasswordRequiredMessage);
        if (string.IsNullOrWhiteSpace(sourcePath))
            throw new ValidationException("Укажите путь к файлу резервной копии.");
        if (!File.Exists(sourcePath))
            throw new ValidationException("Файл резервной копии не найден.");

        byte[] fileBytes;
        try
        {
            fileBytes = File.ReadAllBytes(sourcePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ValidationException("Не удалось прочитать файл резервной копии.");
        }

        if (fileBytes.Length <= HeaderSize || !HasMagic(fileBytes))
            throw new ValidationException(BadBackupMessage);

        var salt = new byte[SaltSize];
        var nonce = new byte[NonceSize];
        var tag = new byte[TagSize];
        Buffer.BlockCopy(fileBytes, Magic.Length, salt, 0, SaltSize);
        Buffer.BlockCopy(fileBytes, Magic.Length + SaltSize, nonce, 0, NonceSize);
        Buffer.BlockCopy(fileBytes, Magic.Length + SaltSize + NonceSize, tag, 0, TagSize);

        var ciphertextLength = fileBytes.Length - HeaderSize;
        var ciphertext = new byte[ciphertextLength];
        Buffer.BlockCopy(fileBytes, HeaderSize, ciphertext, 0, ciphertextLength);

        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, KeySize);
        var compressed = new byte[ciphertextLength];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, ciphertext, tag, compressed);
        }
        catch (CryptographicException)
        {
            throw new ValidationException(BadBackupMessage);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        // Распаковка Brotli.
        byte[] dbBytes;
        try
        {
            using var input = new MemoryStream(compressed);
            using var brotli = new BrotliStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            brotli.CopyTo(output);
            dbBytes = output.ToArray();
        }
        catch (InvalidDataException)
        {
            throw new ValidationException(BadBackupMessage);
        }

        // Проверка заголовка SQLite.
        if (dbBytes.Length < SqliteHeader.Length || !dbBytes.AsSpan(0, SqliteHeader.Length).SequenceEqual(SqliteHeader))
            throw new ValidationException(NotOurDatabaseMessage);

        var tempPath = Path.Combine(Path.GetTempPath(), $"DubIKlen_import_{Guid.NewGuid():N}.db");
        try
        {
            try
            {
                File.WriteAllBytes(tempPath, dbBytes);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ValidationException("Не удалось проверить файл базы данных.");
            }
            ValidateDatabaseFile(tempPath);
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
                // Временный файл не критичен для результата импорта.
            }
        }

        var dbPath = Database.DbPath;
        if (string.IsNullOrWhiteSpace(dbPath))
            throw new InvalidOperationException("База данных не инициализирована.");

        // Закрываем соединения пула, чтобы заменить файл БД без блокировки.
        SqliteConnection.ClearAllPools();
        try
        {
            if (File.Exists(dbPath))
                File.Copy(dbPath, dbPath + ".bak", overwrite: true);
            File.WriteAllBytes(dbPath, dbBytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ValidationException("Не удалось заменить файл базы данных.");
        }
    }

    private static bool HasMagic(byte[] data)
    {
        return data.Length >= Magic.Length && data.AsSpan(0, Magic.Length).SequenceEqual(Magic);
    }

    /// <summary>
    /// Проверяет целостность файла SQLite и наличие обязательных таблиц приложения.
    /// </summary>
    private static void ValidateDatabaseFile(string path)
    {
        try
        {
            using var conn = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
            conn.Open();

            using (var integrity = conn.CreateCommand())
            {
                integrity.CommandText = "PRAGMA integrity_check;";
                var result = integrity.ExecuteScalar()?.ToString();
                if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
                    throw new ValidationException(NotOurDatabaseMessage);
            }

            using (var tables = conn.CreateCommand())
            {
                var placeholders = string.Join(", ", RequiredTables.Select(t => $"'{t}'"));
                tables.CommandText =
                    $"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name IN ({placeholders});";
                var count = Convert.ToInt64(tables.ExecuteScalar() ?? 0L);
                if (count != RequiredTables.Length)
                    throw new ValidationException(NotOurDatabaseMessage);
            }
        }
        catch (SqliteException)
        {
            throw new ValidationException(NotOurDatabaseMessage);
        }
    }
}
