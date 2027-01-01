// ReSharper disable All

using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using CelloManager.Core.Logic.Feedback;
using CelloManager.Core.Logic.Https;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.Core.Tests.Https;

/// <summary>HTTPS with a disposable data folder that outlives simulated restarts, and a clock that only moves when told.</summary>
internal sealed class HttpsFixture : IDisposable
{
    public const string Computer = "BUERO-PC";
    public const int HttpPort = 5000;

    public static readonly DateTimeOffset Start = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly string _path = Directory.CreateTempSubdirectory("CelloManager.Https-").FullName;
    private HttpsServer? _server;

    public TestClock Clock { get; } = new();

    public FakeRestart Restarts { get; } = new();

    public BackgroundWork Work { get; } = new();

    public RecordingLogger Log { get; } = new();

    public List<string> Names { get; } = [Computer, "buero-pc.local", "localhost"];

    public List<IPAddress> Addresses { get; } = [IPAddress.Parse("192.168.1.10")];

    public Dictionary<string, string?> Configuration { get; } = [];

    /// <summary>Whether the server was started by the start script.</summary>
    public bool CanRestart { get; set; }

    public string DataDirectory => Path.Combine(_path, "Daten");

    public string HttpsDirectory => Path.Combine(DataDirectory, "Https");

    public HttpsServer Server => _server ?? throw new InvalidOperationException("The server is not running.");

    public HttpsStatus Status => Server.CurrentStatus;

    public string GetPath(string name) => Path.Combine(_path, name);

    /// <summary>Ends the running server and starts it again as after a restart of the program.</summary>
    public HttpsFixture Run()
    {
        _server?.Dispose();
        Directory.CreateDirectory(DataDirectory);
        HttpsStart start = HttpsStart.Read(new ConfigurationBuilder().AddInMemoryCollection(Configuration).Build(), DataDirectory);
        _server = new HttpsServer(start, new HttpsEnvironment([.. Names], () => [.. Addresses], [HttpPort], CanRestart), Restarts, Work, Clock, Log);
        _server.Check();
        return this;
    }

    /// <summary>Turns HTTPS on in the options and restarts.</summary>
    public HttpsFixture RunWithHttps(string? certificateFile = null, string? keyFile = null, string? password = null)
    {
        Run();
        Assert.Equal(HttpsResult.Done, Server.TurnOn(new HttpsInput(5001, certificateFile, keyFile, password)));
        return Run();
    }

    public string AddPfx(string name, X509Certificate2 certificate, string? password = null)
    {
        string path = GetPath(name);
        TestCertificate.WritePfx(path, certificate, password);
        return path;
    }

    public void Pass(TimeSpan time)
    {
        Clock.Now += time;
        Server.Check();
    }

    /// <summary>The certificate that new connections receive.</summary>
    public X509Certificate2 GetCertificate()
    {
        TlsCertificate? certificate = Server.Certificate;
        Assert.NotNull(certificate);
        return certificate.Certificate;
    }

    public void Dispose()
    {
        _server?.Dispose();
        Directory.Delete(_path, true);
    }

    internal sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = Start;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    internal sealed class FakeRestart : IServerRestart
    {
        private int _count;

        public int Count => Volatile.Read(ref _count);

        public void Restart() => Interlocked.Increment(ref _count);
    }

    internal sealed class FixedAccess(FeedbackAccess access) : IFeedbackAccessSource
    {
        public Task<FeedbackAccess> GetAccess() => Task.FromResult(access);
    }

    internal sealed class RecordingLogger : ILogger<HttpsServer>, ILogger<HttpsManager>
    {
        public ConcurrentQueue<(LogLevel Level, string Text)> Entries { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Enqueue((logLevel, $"{formatter(state, exception)} {exception}"));
    }
}
