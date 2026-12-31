// ReSharper disable All

using System.Diagnostics;
using System.Text;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

/// <summary>
///     Runs the start script for Linux with small programs in place of the server, on Windows in WSL. The cases are in
///     linux-start-script-tests.sh. The real program is checked by scripts/Test-LinuxRelease.sh.
/// </summary>
public sealed class LinuxStartScriptTests
{
    private const int SkippedCode = 77;

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);
    private static readonly Lazy<Task<bool>> IsShellAvailable = new(FindShell);

    [Theory]
    [InlineData("starts-active-version")]
    [InlineData("starts-through-a-link")]
    [InlineData("restarts-after-an-update")]
    [InlineData("reports-a-failure-once")]
    [InlineData("names-missing-libicu")]
    [InlineData("reports-a-missing-program")]
    [InlineData("reports-a-foreign-folder")]
    [InlineData("signal-TERM")]
    [InlineData("signal-HUP")]
    [InlineData("ctrl-c")]
    [InlineData("does-not-restart-while-stopping")]
    [InlineData("failure-while-stopping")]
    [InlineData("second-start")]
    [InlineData("unrelated-programs")]
    public async Task Case(string name)
    {
        Assert.SkipUnless(await IsShellAvailable.Value, "Neither Linux nor a WSL distribution is available.");

        (int code, string output) = await Run("sh", "Src/CelloManager.Core.Tests/Updates/linux-start-script-tests.sh", "scripts/deployment/cellomanager-starten.sh", name);

        Assert.SkipWhen(code == SkippedCode, output);
        Assert.True(code == 0, output);
    }

    private static async Task<bool> FindShell()
    {
        if(OperatingSystem.IsLinux()) return true;
        if(!OperatingSystem.IsWindows()) return false;

        try
        {
            return (await Run("sh", "-c", "command -v timeout mkfifo")).Code == 0;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or TimeoutException)
        {
            return false;
        }
    }

    private static async Task<(int Code, string Output)> Run(string program, params string[] arguments)
    {
        ProcessStartInfo info = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("wsl.exe", ["--cd", RepositoryFile.Root, "--exec", program, .. arguments])
            : new ProcessStartInfo(program, arguments) { WorkingDirectory = RepositoryFile.Root };
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.RedirectStandardInput = info.RedirectStandardOutput = info.RedirectStandardError = true;
        info.StandardOutputEncoding = info.StandardErrorEncoding = Encoding.UTF8;
        using Process process = Process.Start(info)!;
        process.StandardInput.Close();
        Task<string> output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        Task<string> error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        try
        {
            await process.WaitForExitAsync(TestContext.Current.CancellationToken).WaitAsync(Limit);
        }
        catch (TimeoutException)
        {
            process.Kill(true);
            throw;
        }

        return (process.ExitCode, await output + await error);
    }
}
