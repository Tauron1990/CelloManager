using System.Globalization;
using System.Runtime.InteropServices;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Updates;
using Microsoft.Extensions.Configuration.Json;

namespace CelloManager.UI.Hosting;

/// <summary>The part of an update that runs before any service or database exists.</summary>
public static class UpdateStart
{
    /// <summary>Adds the settings beside the start script. They override the bundled ones, but not environment variables and arguments.</summary>
    public static void AddInstallationSettings(ConfigurationManager configuration, Installation installation)
    {
        JsonConfigurationSource source = new() { Path = Path.GetFileName(installation.SettingsFile), Optional = true };
        source.FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(installation.RootDirectory);
        int index = configuration.Sources.Select((item, position) => item is JsonConfigurationSource ? position + 1 : 0).Max();
        configuration.Sources.Insert(index, source);
    }

    /// <summary>Returns the exit code of the program, or null if the server has to start.</summary>
    public static async Task<int?> Run(StartMode mode, Installation? installation, string? databaseDirectory, string[] args, CancellationToken stopSignal)
    {
        if(installation is null || mode is StartMode.Normal or StartMode.FirstStart) return null;

        if(mode == StartMode.Supervise) return await Supervise(installation, databaseDirectory, args, stopSignal).ConfigureAwait(false);

        await Console.Error.WriteLineAsync($"FEHLER: Ein Update ist noch nicht abgeschlossen. Bitte CelloManager mit \"{ServerPlatform.Current.StartScriptName}\" starten.").ConfigureAwait(false);
        return 1;
    }

    private static async Task<int> Supervise(Installation installation, string? databaseDirectory, string[] args, CancellationToken stopSignal)
    {
        using CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(stopSignal);
        using PosixSignalRegistration interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
        using PosixSignalRegistration close = PosixSignalRegistration.Create(PosixSignal.SIGHUP, Stop);
        using PosixSignalRegistration terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);
        try
        {
            UpdateSupervisor supervisor = new(
                new InstallationStateFile(installation.RootDirectory),
                new DatabaseBackup(DataModule.GetDirectory(databaseDirectory)),
                new VersionLauncher(installation),
                message => Report(installation, message),
                UpdateSupervisor.StartLimit);
            return await supervisor.Run(args, stopping.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Report(installation, $"FEHLER: Das Update konnte nicht abgeschlossen werden: {exception.Message}");
            return 1;
        }

        // Ctrl+C reaches the new version, too; this program waits for its end. When the window is closed, Windows ends both
        // at once, and an unconfirmed update stays pending.
        void Stop(PosixSignalContext context)
        {
            context.Cancel = true;
            stopping.Cancel();
        }
    }

    // The file comes first, because the error output fails after the terminal was closed.
    private static void Report(Installation installation, string message)
    {
        AppendToLog(installation, message);
        try
        {
            // The start script hides the standard output.
            Console.Error.WriteLine(message);
        }
        catch (IOException)
        {
            // The message is already in the file.
        }
    }

    private static void AppendToLog(Installation installation, string message)
    {
        try
        {
            Directory.CreateDirectory(installation.LogDirectory);
            string time = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture);
            File.AppendAllText(Path.Combine(installation.LogDirectory, "update.txt"), $"{time} {message}{Environment.NewLine}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The message is still shown in the window.
        }
    }
}
