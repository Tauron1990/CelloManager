using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Updates;

/// <param name="installation">The installation of the running program.</param>
/// <param name="platform">System of the server.</param>
/// <param name="databaseDirectory">Folder of the databases, whose backup and way back need space, too.</param>
/// <param name="source">Provides the ZIP.</param>
/// <param name="space">Measures the file system of a folder.</param>
/// <param name="timeProvider">Clock.</param>
/// <param name="logger">Receives problems of the clean-up.</param>
public sealed class UpdateInstaller(
    Installation installation,
    ServerPlatform platform,
    string databaseDirectory,
    IReleaseSource source,
    Func<string, FolderSpace> space,
    TimeProvider timeProvider,
    ILogger<UpdateInstaller> logger) : IUpdateInstaller
{
    // The ZIP, about twice its size unpacked and a reserve.
    private const int SpaceFactor = 4;

    // The backup and the second copy that the way back writes beside it.
    private const int DatabaseCopies = 2;
    private const string NothingChanged = "Es wurde nichts verändert.";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly InstallationStateFile _file = new(installation.RootDirectory);
    private readonly string _workDirectory = Path.Combine(installation.VersionsDirectory, ".update");

    public UpdateResult? LastUpdate => _file.Read()?.LastUpdate;

    public async Task Prepare(ReleaseInfo release, Action<UpdateStep, int> progress, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await PrepareVersion(release, progress, cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidDataException exception)
        {
            throw new UpdateException($"Das heruntergeladene ZIP ist beschädigt. {NothingChanged} Bitte das Update noch einmal starten.", exception);
        }
        catch (OperationCanceledException exception)
        {
            throw CreateInterrupted(exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new UpdateException(
                "Die neue Version konnte nicht im Programmordner gespeichert werden. "
              + $"{NothingChanged} Bitte Schreibrechte, freien Speicherplatz und den Virenscanner prüfen und das Update noch einmal starten.",
                exception);
        }
        finally
        {
            RemoveLeftovers();
            _gate.Release();
        }
    }

    /// <summary>Removes leftovers and, if the active version runs, all versions except it and the previous one. Problems are only logged.</summary>
    public async Task CleanUp()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            RemoveLeftovers();
            RemoveOldVersions();
        }
        catch (Exception exception)
        {
            logger.LogWarning(new EventId(7011, "UpdateCleanUpFailed"), exception, "Old versions could not be removed");
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task PrepareVersion(ReleaseInfo release, Action<UpdateStep, int> progress, CancellationToken cancellationToken)
    {
        DeleteWorkDirectory();
        CheckSpace(release);
        Directory.CreateDirectory(_workDirectory);
        string package = Path.Combine(_workDirectory, "paket.zip");
        await Download(release, package, progress, cancellationToken).ConfigureAwait(false);
        await Verify(release, package, progress, cancellationToken).ConfigureAwait(false);
        string content = await Extract(package, progress, cancellationToken).ConfigureAwait(false);
        CheckContent(content, release.Version.ToString(3));
        AllowExecution(content, release.Version.ToString(3));
        Switch(content, release.Version.ToString(3));
    }

    private void CheckSpace(ReleaseInfo release)
    {
        long program = release.Size * SpaceFactor;
        long databases = Directory.Exists(databaseDirectory) ? new DirectoryInfo(databaseDirectory).EnumerateFiles("*.db*").Sum(file => file.Length) * DatabaseCopies : 0;
        FolderSpace programSpace = space(installation.RootDirectory);
        FolderSpace databaseSpace = space(databaseDirectory);
        bool isShared = string.Equals(programSpace.FileSystem, databaseSpace.FileSystem, StringComparison.Ordinal);
        if(programSpace.Available < (isShared ? program + databases : program) || databaseSpace.Available < databases)
        {
            long megabytes = (program + databases + 999_999) / 1_000_000;
            throw new UpdateException(
                $"Es ist zu wenig Speicherplatz frei. Benötigt werden etwa {megabytes.ToString(CultureInfo.InvariantCulture)} MB. "
              + $"{NothingChanged} Bitte Speicherplatz freigeben und das Update noch einmal starten.");
        }
    }

    private async Task Download(ReleaseInfo release, string package, Action<UpdateStep, int> progress, CancellationToken cancellationToken)
    {
        progress(UpdateStep.Downloading, 0);
        try
        {
            await source.Download(release, package, percentage => progress(UpdateStep.Downloading, percentage), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is HttpRequestException or HttpIOException or IOException { InnerException: System.Net.Sockets.SocketException })
        {
            throw CreateInterrupted(exception);
        }
    }

    private static async Task Verify(ReleaseInfo release, string package, Action<UpdateStep, int> progress, CancellationToken cancellationToken)
    {
        progress(UpdateStep.Verifying, 0);
        FileStream stream = FileRetry.Run(() => File.OpenRead(package));
        await using (stream.ConfigureAwait(false))
        {
            byte[] hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
            if(!string.Equals(Convert.ToHexString(hash), release.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new UpdateException($"Die Prüfsumme des Downloads ist falsch, er wurde deshalb gelöscht. {NothingChanged} Bitte das Update noch einmal starten.");
            }
        }
    }

    private async Task<string> Extract(string package, Action<UpdateStep, int> progress, CancellationToken cancellationToken)
    {
        progress(UpdateStep.Extracting, 0);
        string content = Path.Combine(_workDirectory, "inhalt");

        // Rejects entries outside of the folder with an IOException.
        await ZipFile.ExtractToDirectoryAsync(package, content, cancellationToken).ConfigureAwait(false);
        return content;
    }

    private void CheckContent(string content, string version)
    {
        string script = Path.Combine(content, platform.StartScriptName);
        string program = Path.Combine(content, Installation.VersionsFolder, version);
        string[] required = [script, Path.Combine(program, platform.ExecutableName), Path.Combine(program, "wwwroot", "index.html")];
        if(!Array.TrueForAll(required, File.Exists))
        {
            throw new UpdateException($"Das heruntergeladene ZIP ist unvollständig. {NothingChanged} Bitte das Update später noch einmal starten.");
        }

        if(platform.ReadScriptNumber(FileRetry.Run(() => File.ReadAllText(script))) > installation.StartScript)
        {
            throw new UpdateException($"Die neue Version braucht ein neueres Startskript. {NothingChanged} Bitte die neue Version von Hand installieren, wie in LIESMICH.txt beschrieben.");
        }
    }

    // The ZIP contains no permissions, and the running version starts the new one without the start script.
    private void AllowExecution(string content, string version)
    {
        if(OperatingSystem.IsWindows()) return;

        string program = Path.Combine(content, Installation.VersionsFolder, version, platform.ExecutableName);
        File.SetUnixFileMode(program, File.GetUnixFileMode(program) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
    }

    /// <summary>From the stored state on, the next start is the first start of the new version.</summary>
    private void Switch(string content, string version)
    {
        string target = installation.GetVersionDirectory(version);
        if(Directory.Exists(target)) FileRetry.Run(() => Directory.Delete(target, true));
        FileRetry.Run(() => Directory.Move(Path.Combine(content, Installation.VersionsFolder, version), target));
        try
        {
            InstallationState state = _file.Read() ?? new InstallationState(installation.Version);
            _file.Write(state with { Active = installation.Version, Pending = new PendingUpdate(version, timeProvider.GetUtcNow()) });
        }
        catch
        {
            FileRetry.Run(() => Directory.Delete(target, true));
            throw;
        }
    }

    private void RemoveOldVersions()
    {
        string[] versions = [.. Directory.GetDirectories(installation.VersionsDirectory).Select(path => Path.GetFileName(path)).Where(Installation.IsVersion)];
        InstallationState? state = _file.Read();

        // A version that was started directly must not remove the one that the start script uses.
        if(!string.Equals(state?.Active, installation.Version, StringComparison.Ordinal)) return;

        Version running = Version.Parse(installation.Version);
        string? previous = state!.Previous ?? versions.Where(version => Version.Parse(version) < running).MaxBy(Version.Parse);
        foreach (string version in versions.Except([installation.Version, previous, state.Pending?.Version], StringComparer.Ordinal).OfType<string>())
        {
            try
            {
                Directory.Delete(installation.GetVersionDirectory(version), true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(new EventId(7010, "OldVersionNotRemoved"), exception, "Version {Version} could not be removed", version);
            }
        }
    }

    private void RemoveLeftovers()
    {
        try
        {
            DeleteWorkDirectory();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(new EventId(7011, "UpdateCleanUpFailed"), exception, "The working folder of the update could not be removed");
        }
    }

    private void DeleteWorkDirectory()
    {
        if(Directory.Exists(_workDirectory)) FileRetry.Run(() => Directory.Delete(_workDirectory, true));
    }

    private static UpdateException CreateInterrupted(Exception exception)
        => new($"Der Download wurde unterbrochen. {NothingChanged} Bitte die Internetverbindung prüfen und das Update noch einmal starten.", exception);
}
