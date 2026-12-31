// ReSharper disable All

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using CelloManager.Core.Logic.Updates;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>
///     Runs the real start script with the real host in a disposable installation, always with a disposable database folder.
///     The tests are skipped while another CelloManager runs on this machine, because the script then refuses to start.
/// </summary>
public sealed class StartScriptTests : IAsyncDisposable
{
    private const string ScriptName = "CelloManager starten.cmd";
    private const string ProcessName = "CelloManager.UI.Hosting";

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    private readonly string _path = Directory.CreateTempSubdirectory("CelloManager.Skript-").FullName;
    private readonly StringBuilder _output = new();
    private readonly int _port = FreePort();
    private Process? _window;

    private string Root => Path.Combine(_path, "Cello Manager & Büro");

    private string Databases => Path.Combine(_path, "Daten mit Leerzeichen");

    private InstallationStateFile State => new(Root);

    [Fact]
    public async Task ScriptStartsTheActiveVersionWithTheSettingsBesideIt()
    {
        AddVersion("1.0.0");
        File.WriteAllText(Path.Combine(Root, "Versionen", "1.0.0", "appsettings.json"), """{ "PathBase": "/mitgeliefert" }""");
        File.WriteAllText(Path.Combine(Root, "appsettings.json"), """{ "PathBase": "/eigene" }""");
        File.WriteAllText(Path.Combine(Root, "Versionen", "aktiv.txt"), "1.0.0\r\n");

        Start();

        await WaitForServer("1.0.0", "/eigene/health");
        Assert.Contains("<base href=\"/eigene/\" />", await Get("/eigene/"), StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(Databases, "spools.db")));
        Assert.NotEmpty(Directory.GetFiles(Path.Combine(Root, "Log")));
        Assert.False(Directory.Exists(Path.Combine(Root, "Versionen", "1.0.0", "Log")));
    }

    [Fact]
    public async Task ReadyVersionReplacesThePreviousOne()
    {
        AddVersion("1.0.0");
        AddVersion("2.0.0");
        Directory.CreateDirectory(Path.Combine(Root, "Versionen", "0.9.0"));
        PendingUpdate update = CreatePendingUpdate();

        Start();

        // The same port and database folder prove that the arguments are passed on.
        await WaitForServer("2.0.0", "/health");
        await WaitUntil(() => State.Read() is { Active: "2.0.0", Pending: null });
        Assert.Equal(("1.0.0", "2.0.0", null), (State.Read()!.Previous, State.Read()!.LastUpdate?.Version, State.Read()!.LastUpdate?.Failure));
        Assert.Equal("vorher", ReadMarker(Path.Combine(new DatabaseBackup(Databases).GetDirectory(update), "spools.db")));
        await WaitUntil(() => !Directory.Exists(Path.Combine(Root, "Versionen", "0.9.0")));
        Assert.True(Directory.Exists(Path.Combine(Root, "Versionen", "1.0.0")));
    }

    [Fact]
    public async Task BrokenVersionIsReplacedByThePreviousOne()
    {
        AddVersion("1.0.0");
        AddVersion("2.0.0");
        File.Delete(Path.Combine(Root, "Versionen", "2.0.0", "CelloManager.Core.dll"));
        CreatePendingUpdate();

        Start();

        await WaitForServer("1.0.0", "/health");
        InstallationState state = State.Read()!;
        Assert.Equal(("1.0.0", null, "2.0.0"), (state.Active, state.Pending, state.LastUpdate?.Version));
        Assert.False(string.IsNullOrWhiteSpace(state.LastUpdate?.Failure));
        Assert.Equal("vorher", ReadMarker(Path.Combine(Databases, "spools.db")));
        await WaitUntil(() => !Directory.Exists(Path.Combine(Root, "Versionen", "2.0.0")));
    }

    [Fact]
    public async Task IfNoVersionStartsTheWindowShowsTheErrorAndEnds()
    {
        AddVersion("1.0.0");
        File.Delete(Path.Combine(Root, "Versionen", "1.0.0", "CelloManager.Core.dll"));
        File.WriteAllText(Path.Combine(Root, "Versionen", "aktiv.txt"), "1.0.0\r\n");

        Start();
        await _window!.WaitForExitAsync(TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);

        Assert.Equal(1, _window.ExitCode);
        Assert.Contains("FEHLER", Output, StringComparison.Ordinal);
        Assert.Contains("Sicherungen", Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("1.0.0")]
    public async Task MissingProgramIsReported(string? active)
    {
        AddVersion("0.9.0");
        if(active is not null) File.WriteAllText(Path.Combine(Root, "Versionen", "aktiv.txt"), active + "\r\n");
        else File.Delete(Path.Combine(Root, "Versionen", "aktiv.txt"));

        Start();
        await _window!.WaitForExitAsync(TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);

        Assert.Equal(1, _window.ExitCode);
        Assert.Contains("Alle extrahieren", Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ScriptIsAPlainAsciiBatchFileWithItsNumber()
    {
        string text = File.ReadAllText(ScriptPath);

        Assert.All(text, character => Assert.InRange(character, '\t', '~'));
        Assert.DoesNotContain("powershell", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("set \"CELLOMANAGER_STARTSKRIPT=1\"", text, StringComparison.Ordinal);
    }

    public async ValueTask DisposeAsync()
    {
        if(_window is not null)
        {
            if(!_window.HasExited) _window.Kill(true);
            await _window.WaitForExitAsync(CancellationToken.None);
            _window.Dispose();
        }

        // Killed processes release their files with a short delay.
        for (int attempt = 0; Directory.Exists(_path); attempt++)
        {
            try
            {
                Directory.Delete(_path, true);
            }
            catch (Exception e) when (attempt < 50 && e is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(100, CancellationToken.None);
            }
        }
    }

    private static string ScriptPath
    {
        get
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(directory!.FullName, "CelloManager.slnx")))
            {
                directory = directory.Parent;
            }

            return Path.Combine(directory.FullName, "scripts", "deployment", ScriptName);
        }
    }

    private string Output
    {
        get
        {
            lock (_output) return _output.ToString();
        }
    }

    private void Start()
    {
        Assert.SkipWhen(Process.GetProcessesByName(ProcessName).Length > 0, "Another CelloManager is running on this machine.");
        File.Copy(ScriptPath, Path.Combine(Root, ScriptName));
        ProcessStartInfo info = new("cmd.exe")
                                {
                                    Arguments = $"/d /s /c \"\"{Path.Combine(Root, ScriptName)}\" --DatabaseDirectory=\"{Databases}\" --urls=http://127.0.0.1:{_port}\"",
                                    UseShellExecute = false,
                                    CreateNoWindow = true,
                                    RedirectStandardInput = true,
                                    RedirectStandardOutput = true,
                                    RedirectStandardError = true,
                                };
        _window = new Process { StartInfo = info };
        _window.OutputDataReceived += (_, line) => Append(line.Data);
        _window.ErrorDataReceived += (_, line) => Append(line.Data);
        _window.Start();
        _window.BeginOutputReadLine();
        _window.BeginErrorReadLine();
        // Answers the pause of the script.
        _window.StandardInput.Close();

        void Append(string? line)
        {
            lock (_output) _output.AppendLine(line);
        }
    }

    private void AddVersion(string version)
    {
        string target = Path.Combine(Root, "Versionen", version);
        foreach (string file in Directory.EnumerateFiles(AppContext.BaseDirectory, "*", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(AppContext.BaseDirectory, file);
            if(relative.StartsWith("runtimes", StringComparison.Ordinal) && !relative.Contains("win", StringComparison.Ordinal)) continue;
            if(relative.StartsWith("Log", StringComparison.Ordinal)) continue;
            string copy = Path.Combine(target, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
    }

    private PendingUpdate CreatePendingUpdate()
    {
        Directory.CreateDirectory(Databases);
        using (SqliteConnection connection = Open(Path.Combine(Databases, "spools.db")))
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE Marker (Text TEXT); INSERT INTO Marker VALUES ('vorher')";
            command.ExecuteNonQuery();
        }

        PendingUpdate update = new("2.0.0", DateTimeOffset.UtcNow);
        State.Write(new InstallationState("1.0.0", "0.9.0", update));
        return update;
    }

    private static string? ReadMarker(string path)
    {
        using SqliteConnection connection = Open(path);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT Text FROM Marker";
        return command.ExecuteScalar() as string;
    }

    private static SqliteConnection Open(string path)
    {
        SqliteConnection connection = new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ConnectionString);
        connection.Open();
        return connection;
    }

    /// <summary>Waits until the address answers and the program of the version runs.</summary>
    private async Task WaitForServer(string version, string address)
    {
        string expected = Path.Combine(Root, "Versionen", version, "CelloManager.UI.Hosting.exe");
        await WaitUntil(async () => await Get(address) is not null
                                 && Process.GetProcessesByName(ProcessName).Any(process => string.Equals(process.MainModule?.FileName, expected, StringComparison.OrdinalIgnoreCase)));
    }

    private async Task<string?> Get(string address)
    {
        using HttpClient client = new() { Timeout = TimeSpan.FromSeconds(5) };
        try
        {
            using HttpResponseMessage response = await client.GetAsync($"http://127.0.0.1:{_port}{address}", TestContext.Current.CancellationToken);
            return response.StatusCode == HttpStatusCode.OK ? await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken) : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    private Task WaitUntil(Func<bool> condition) => WaitUntil(() => Task.FromResult(condition()));

    private async Task WaitUntil(Func<Task<bool>> condition)
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (!await condition())
        {
            Assert.False(_window!.HasExited, "The script has ended: " + Output);
            Assert.True(watch.Elapsed < Limit, "Timeout: " + Output);
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }
    }

    private static int FreePort()
    {
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
