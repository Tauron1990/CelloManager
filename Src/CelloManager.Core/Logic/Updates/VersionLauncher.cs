using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CelloManager.Core.Logic.Updates;

/// <summary>Starts another version of the installation as a child process in the same window.</summary>
public sealed class VersionLauncher(Installation installation) : IVersionLauncher
{
    public IVersionProcess Start(string version, IReadOnlyList<string> arguments)
    {
        ProcessStartInfo info = new(Path.Combine(installation.GetVersionDirectory(version), ServerPlatform.Current.ExecutableName), arguments)
                                {
                                    UseShellExecute = false,
                                    KillOnParentExit = true,
                                };
        info.Environment[Installation.FirstStartVariable] = version;
        return new VersionProcess(Process.Start(info) ?? throw new InvalidOperationException("The program was not started."));
    }

    private sealed class VersionProcess : IVersionProcess
    {
        private readonly Process _process;

        public VersionProcess(Process process)
        {
            _process = process;
            Exit = WaitForExit(process);
        }

        public Task<int> Exit { get; }

        public void Stop()
        {
            // Windows informs all programs of the window itself.
            if(OperatingSystem.IsWindows()) return;

            try
            {
                _process.Signal(PosixSignal.SIGTERM);
            }
            catch (InvalidOperationException)
            {
                // The program has already ended.
            }
        }

        public void Kill() => _process.Kill(true);

        public void Dispose() => _process.Dispose();

        private static async Task<int> WaitForExit(Process process)
        {
            await process.WaitForExitAsync().ConfigureAwait(false);
            return process.ExitCode;
        }
    }
}
