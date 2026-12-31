using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace CelloManager.Core.Logic.Updates;

/// <summary>Saves and restores the databases around an update. Only used while no server has them open.</summary>
public sealed partial class DatabaseBackup(string databaseDirectory)
{
    public const string FolderName = "Sicherungen";
    public const int KeptBackups = 3;

    private const string IncompleteSuffix = ".tmp";
    private static readonly string[] DatabaseNames = ["spools.db", "tasks.db"];

    private readonly string _backups = Path.Combine(databaseDirectory, FolderName);

    /// <summary>The folder of the backup that belongs to the update; it only exists when the backup is complete.</summary>
    public string GetDirectory(PendingUpdate update)
        => Path.Combine(_backups, $"{update.Since.UtcDateTime.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture)}_vor_{update.Version}");

    /// <summary>Saves both databases, unless this update already has a complete backup, and removes the oldest backups.</summary>
    public void Create(PendingUpdate update)
    {
        string directory = GetDirectory(update);
        if(Directory.Exists(directory)) return;

        // Only the final name marks a complete backup.
        string temporary = directory + IncompleteSuffix;
        if(Directory.Exists(temporary)) FileRetry.Run(() => Directory.Delete(temporary, true));
        Directory.CreateDirectory(temporary);
        foreach (string name in DatabaseNames)
        {
            string source = Path.Combine(databaseDirectory, name);
            if(File.Exists(source)) Copy(source, Path.Combine(temporary, name));
        }

        FileRetry.Run(() => Directory.Move(temporary, directory));
        RemoveOldBackups(directory);
    }

    /// <summary>Restores the state of the backup; does nothing if the update has none. Can be repeated after an interruption.</summary>
    public void Restore(PendingUpdate update)
    {
        string directory = GetDirectory(update);
        if(!Directory.Exists(directory)) return;

        foreach (string name in DatabaseNames)
        {
            string source = Path.Combine(directory, name);
            string target = Path.Combine(databaseDirectory, name);
            string temporary = target + IncompleteSuffix;
            if(File.Exists(source)) CopyToDisk(source, temporary);

            // A write-ahead log of the new version would damage the restored database, so it has to go first.
            FileRetry.Run(() => File.Delete(target + "-wal"));
            FileRetry.Run(() => File.Delete(target + "-shm"));
            FileRetry.Run(() => File.Delete(target + "-journal"));
            if(File.Exists(source)) FileRetry.Run(() => File.Move(temporary, target, true));
            else FileRetry.Run(() => File.Delete(target));
        }
    }

    private void RemoveOldBackups(string current)
    {
        try
        {
            string[] old = [.. Directory.GetDirectories(_backups)
                                        .Where(path => BackupPattern().IsMatch(Path.GetFileName(path)) && !string.Equals(path, current, StringComparison.OrdinalIgnoreCase))
                                        .OrderDescending(StringComparer.Ordinal)
                                        .Skip(KeptBackups - 1)];
            foreach (string directory in old)
            {
                Directory.Delete(directory, true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // An old backup that cannot be removed now is removed after the next update.
        }
    }

    private static void CopyToDisk(string source, string target)
    {
        using FileStream input = FileRetry.Run(() => File.OpenRead(source));
        using FileStream output = FileRetry.Run(() => File.Create(target));
        input.CopyTo(output);
        output.Flush(true);
    }

    // SQLite includes the write-ahead log that a killed server leaves behind; a plain file copy would lose it.
    private static void Copy(string source, string target)
    {
        using SqliteConnection input = Open(source, SqliteOpenMode.ReadWrite);
        using SqliteConnection output = Open(target, SqliteOpenMode.ReadWriteCreate);
        input.BackupDatabase(output);
    }

    private static SqliteConnection Open(string path, SqliteOpenMode mode)
    {
        SqliteConnection connection = new(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ConnectionString);
        connection.Open();
        return connection;
    }

    [GeneratedRegex(@"\A\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2}_vor_\d{1,9}\.\d{1,9}\.\d{1,9}\z", RegexOptions.None, 1000)]
    private static partial Regex BackupPattern();
}
