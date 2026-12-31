// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using Microsoft.Data.Sqlite;

namespace CelloManager.Core.Tests.Updates;

/// <summary>A disposable installation folder and a separate disposable database folder.</summary>
internal sealed class UpdateTestDirectory : IDisposable
{
    public static readonly DateTimeOffset Since = new(2026, 12, 31, 10, 20, 30, TimeSpan.Zero);

    private readonly string _path = Directory.CreateTempSubdirectory("CelloManager.Update ä-").FullName;

    public UpdateTestDirectory()
    {
        Directory.CreateDirectory(Versions);
        Directory.CreateDirectory(Databases);
    }

    public string Root => Path.Combine(_path, "Programm");

    public string Versions => Path.Combine(Root, "Versionen");

    public string Databases => Path.Combine(_path, "Daten");

    public string Backups => Path.Combine(Databases, "Sicherungen");

    public string StatePath => Path.Combine(Versions, "aktiv.txt");

    public InstallationStateFile State => new(Root);

    public DatabaseBackup Backup => new(Databases);

    public string[] VersionFolders => [.. Directory.GetDirectories(Versions).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];

    public Installation Installation(string version = "2.2.0", int startScript = 1) => new(Root, version, startScript);

    public string AddVersion(string version)
    {
        string directory = Directory.CreateDirectory(Path.Combine(Versions, version)).FullName;
        File.WriteAllText(Path.Combine(directory, "CelloManager.UI.Hosting.exe"), version);
        return directory;
    }

    /// <summary>Creates or changes a database whose only row is the text. The write-ahead log can be left behind like after a crash.</summary>
    public void WriteDatabase(string name, string text, bool leaveWriteAheadLog = false)
    {
        string path = Path.Combine(Databases, name);
        string target = leaveWriteAheadLog ? Path.Combine(_path, "crash-" + name) : path;
        if(leaveWriteAheadLog && File.Exists(path)) File.Copy(path, target, true);
        using (SqliteConnection connection = Open(target))
        {
            Execute(connection, "PRAGMA journal_mode = 'wal'");
            Execute(connection, "CREATE TABLE IF NOT EXISTS Content (Text TEXT)");
            Execute(connection, "PRAGMA wal_checkpoint(TRUNCATE)");
            Execute(connection, "DELETE FROM Content");
            Execute(connection, $"INSERT INTO Content VALUES ('{text}')");
            if(!leaveWriteAheadLog) return;

            // Copied while the connection is open, because closing it would merge the log into the database.
            CopyShared(target, path);
            CopyShared(target + "-wal", path + "-wal");
        }
    }

    public string? ReadDatabase(string name) => ReadContent(Path.Combine(Databases, name));

    public static string? ReadContent(string path)
    {
        if(!File.Exists(path)) return null;
        using SqliteConnection connection = Open(path);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT Text FROM Content";
        return command.ExecuteScalar() as string;
    }

    public void Dispose() => Directory.Delete(_path, true);

    private static void CopyShared(string source, string target)
    {
        using FileStream input = new(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using FileStream output = File.Create(target);
        input.CopyTo(output);
    }

    private static SqliteConnection Open(string path)
    {
        SqliteConnection connection = new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ConnectionString);
        connection.Open();
        return connection;
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
