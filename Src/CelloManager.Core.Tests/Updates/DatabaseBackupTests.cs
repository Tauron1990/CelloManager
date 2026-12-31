// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class DatabaseBackupTests
{
    private static readonly PendingUpdate Update = new("2.3.0", UpdateTestDirectory.Since);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BackupContainsTheCompleteStateOfBothDatabases(bool leaveWriteAheadLog)
    {
        using UpdateTestDirectory directory = new();
        directory.WriteDatabase("spools.db", "Bestand", leaveWriteAheadLog);
        directory.WriteDatabase("tasks.db", "Aufgaben", leaveWriteAheadLog);

        directory.Backup.Create(Update);

        string backup = directory.Backup.GetDirectory(Update);
        Assert.Equal(directory.Backups, Path.GetDirectoryName(backup));
        Assert.Equal([backup], Directory.GetDirectories(directory.Backups));
        Assert.Equal("Bestand", UpdateTestDirectory.ReadContent(Path.Combine(backup, "spools.db")));
        Assert.Equal("Aufgaben", UpdateTestDirectory.ReadContent(Path.Combine(backup, "tasks.db")));
        Assert.Equal("Bestand", directory.ReadDatabase("spools.db"));
        Assert.Equal("Aufgaben", directory.ReadDatabase("tasks.db"));
    }

    [Fact]
    public void RestoreReturnsToTheStateBeforeTheUpdate()
    {
        using UpdateTestDirectory directory = new();
        directory.WriteDatabase("spools.db", "vorher");
        directory.WriteDatabase("tasks.db", "vorher");
        directory.Backup.Create(Update);
        directory.WriteDatabase("spools.db", "nachher", leaveWriteAheadLog: true);
        directory.WriteDatabase("tasks.db", "nachher", leaveWriteAheadLog: true);

        directory.Backup.Restore(Update);
        Assert.Equal("vorher", directory.ReadDatabase("spools.db"));
        Assert.Equal("vorher", directory.ReadDatabase("tasks.db"));

        // An interrupted way back starts again.
        directory.Backup.Restore(Update);
        Assert.Equal("vorher", directory.ReadDatabase("spools.db"));
        Assert.True(Directory.Exists(directory.Backup.GetDirectory(Update)));
    }

    [Fact]
    public void DatabaseCreatedByTheNewVersionIsRemovedAgain()
    {
        using UpdateTestDirectory directory = new();
        directory.WriteDatabase("spools.db", "vorher");
        directory.Backup.Create(Update);
        directory.WriteDatabase("tasks.db", "neu", leaveWriteAheadLog: true);

        directory.Backup.Restore(Update);

        Assert.Equal("vorher", directory.ReadDatabase("spools.db"));
        Assert.Empty(Directory.GetFiles(directory.Databases, "tasks.db*"));
    }

    [Fact]
    public void ExistingBackupOfTheSameUpdateIsKept()
    {
        using UpdateTestDirectory directory = new();
        directory.WriteDatabase("spools.db", "vorher");
        directory.Backup.Create(Update);
        directory.WriteDatabase("spools.db", "von der neuen Version geändert");

        directory.Backup.Create(Update);

        Assert.Equal("vorher", UpdateTestDirectory.ReadContent(Path.Combine(directory.Backup.GetDirectory(Update), "spools.db")));
    }

    [Fact]
    public void WithoutABackupNothingIsRestored()
    {
        using UpdateTestDirectory directory = new();
        directory.WriteDatabase("spools.db", "Bestand");

        directory.Backup.Restore(Update);

        Assert.Equal("Bestand", directory.ReadDatabase("spools.db"));
    }

    [Fact]
    public void FailedBackupLeavesNothingThatLooksComplete()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "SQLite respects the lock of the test on Windows only");
        using UpdateTestDirectory directory = new();
        directory.WriteDatabase("spools.db", "Bestand");
        directory.WriteDatabase("tasks.db", "Aufgaben");
        using (new FileStream(Path.Combine(directory.Databases, "tasks.db"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.ThrowsAny<Exception>(() => directory.Backup.Create(Update));
        }

        Assert.False(Directory.Exists(directory.Backup.GetDirectory(Update)));

        directory.Backup.Create(Update);
        Assert.Equal("Aufgaben", UpdateTestDirectory.ReadContent(Path.Combine(directory.Backup.GetDirectory(Update), "tasks.db")));
    }

    [Fact]
    public void OnlyTheLastThreeBackupsAreKept()
    {
        using UpdateTestDirectory directory = new();
        directory.WriteDatabase("spools.db", "Bestand");
        string own = Directory.CreateDirectory(Path.Combine(directory.Backups, "Meine Sicherung")).FullName;
        PendingUpdate[] updates = [.. Enumerable.Range(0, 5).Select(number => new PendingUpdate($"2.{number + 8}.0", UpdateTestDirectory.Since.AddDays(number * 20)))];

        foreach (PendingUpdate update in updates)
        {
            directory.Backup.Create(update);
        }

        Assert.Equal(
            updates[2..].Select(directory.Backup.GetDirectory).Append(own).Order(StringComparer.Ordinal),
            Directory.GetDirectories(directory.Backups).Order(StringComparer.Ordinal));
    }

    // A wrong clock must not let the backup that is needed for the way back disappear.
    [Fact]
    public void BackupOfTheCurrentUpdateIsNeverRemoved()
    {
        using UpdateTestDirectory directory = new();
        directory.WriteDatabase("spools.db", "Bestand");
        for (int day = 1; day <= 3; day++)
        {
            directory.Backup.Create(new PendingUpdate("2.4.0", UpdateTestDirectory.Since.AddDays(day)));
        }

        directory.Backup.Create(Update);

        Assert.True(Directory.Exists(directory.Backup.GetDirectory(Update)));
    }
}
