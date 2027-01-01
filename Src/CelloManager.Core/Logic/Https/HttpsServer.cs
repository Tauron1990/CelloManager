using System.Net;
using System.Net.Sockets;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Security.Cryptography.X509Certificates;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Https;

/// <summary>
///     Knows the settings, the certificate and the problems of HTTPS. A problem never leaves this class as an exception, so
///     that the server runs on with HTTP. Passwords and keys never appear in a status, a log entry or a message.
/// </summary>
public sealed class HttpsServer : IDisposable
{
    private const string Loading = "Das Zertifikat wird noch geladen.";
    private const string Unexpected = "HTTPS ist unerwartet fehlgeschlagen. Einzelheiten stehen in der neuesten Datei im Ordner „Log“.";

    // So that the browsers receive the answer and the new state before.
    private static readonly TimeSpan RestartDelay = TimeSpan.FromSeconds(1);

    private readonly HttpsStart _start;
    private readonly HttpsEnvironment _environment;
    private readonly IServerRestart _restart;
    private readonly BackgroundWork _backgroundWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<HttpsServer> _logger;
    private readonly CertificateLoader _loader;
    private readonly BehaviorSubject<HttpsStatus> _status;
    private readonly CancellationTokenSource _disposed = new();

    // Covers every change, including the work with files.
    private readonly Lock _lock = new();

    private volatile LoadedCertificate? _loaded;
    private StoredHttpsSettings _settings;
    private string? _portProblem;
    private string? _loadProblem = Loading;
    private string? _loggedProblem;
    private bool _publishedHttpAccess;
    private bool _isProtected;
    private bool _isChanged;
    private bool _isRestarting;
    private bool _isDisposed;

    public HttpsServer(HttpsStart start, HttpsEnvironment environment, IServerRestart restart, BackgroundWork backgroundWork, TimeProvider timeProvider, ILogger<HttpsServer> logger)
    {
        _start = start;
        _environment = environment;
        _restart = restart;
        _backgroundWork = backgroundWork;
        _timeProvider = timeProvider;
        _logger = logger;
        _settings = start.Settings;
        _loader = new CertificateLoader(start.Files, environment, timeProvider, logger);
        _publishedHttpAccess = IsHttpAllowed;
        Access.Change(_publishedHttpAccess);
        _status = new BehaviorSubject<HttpsStatus>(CreateStatus());
    }

    public HttpAccess Access { get; } = new();

    /// <summary>Whether the server was started with HTTPS.</summary>
    public bool IsActive => _start.Settings.IsEnabled;

    /// <summary>The port with which the server was started.</summary>
    public int Port => _start.Settings.Port;

    /// <summary>The certificate for new connections; null while there is no usable one.</summary>
    public TlsCertificate? Certificate => _loaded?.Tls;

    /// <summary>The root certificate without its private key; null for an own file.</summary>
    public X509Certificate2? RootCertificate => _loaded?.Root;

    public HttpsStatus CurrentStatus => _status.Value;

    // Delivered on other threads, so that a slow browser never blocks a change.
    public IObservable<HttpsStatus> Status => _status.DistinctUntilChanged().ObserveOn(Scheduler.Default);

    private bool IsHttpAllowed => !IsActive || _settings.AllowHttp;

    private string FolderProblem => $"Der Ordner „{_start.Files.Folder}“ lässt sich nicht beschreiben.";

    /// <summary>Loads the certificate and renews it if necessary. Called at the start and then at regular intervals.</summary>
    public void Check()
    {
        lock (_lock)
        {
            Load(isNew: false);
            Publish();
        }
    }

    /// <summary>Called by the web server if it cannot use the port.</summary>
    public void ReportPortProblem(string problem)
    {
        lock (_lock)
        {
            _portProblem = problem;
            Publish();
        }
    }

    public HttpsResult TurnOn(HttpsInput input)
        => Change(() =>
                  {
                      StoredHttpsSettings settings = CreateSettings(input);
                      Validate(settings);

                      // A certificate of CelloManager that is only problematic must not be lost by saving the same again.
                      return Apply(settings, isNew: settings.CertificateFile is not null || _settings.CertificateFile is not null);
                  });

    public HttpsResult TurnOff() => Change(() => Apply(_settings with { IsEnabled = false, AllowHttp = true }, isNew: false));

    public HttpsResult SetAllowHttp(bool isAllowed)
        => Change(() =>
                  {
                      if(!isAllowed && !(_settings.IsEnabled && GetState() == HttpsState.Running)) return HttpsResult.Rejected("HTTP lässt sich nur abschalten, während HTTPS läuft.");

                      return _settings.AllowHttp == isAllowed && _start.Problem is null
                          ? HttpsResult.Done
                          : Apply(_settings with { AllowHttp = isAllowed }, isNew: false);
                  });

    /// <summary>Also possible with fixed settings, because the certificates of CelloManager are never part of the configuration.</summary>
    public HttpsResult CreateRootCertificate()
        => Change(
            () =>
            {
                if(!IsActive || _start.Problem is not null || _settings.CertificateFile is not null || _settings.KeyFile is not null)
                {
                    return HttpsResult.Rejected("HTTPS verwendet zurzeit kein Zertifikat von CelloManager.");
                }

                _loader.CreateRoot();
                Load(isNew: false);
                Publish();
                return HttpsResult.Done;
            },
            isPossibleIfFixed: true);

    /// <summary>Returns the address for other computers. A requested name is kept if the certificate is valid for it.</summary>
    public string GetAddress(string? requestedHost = null)
    {
        string host = _loaded is { } loaded
            ? FindHosts(requestedHost).FirstOrDefault(candidate => CertificateAuthority.IsValidFor(loaded.Tls.Certificate, candidate)) ?? _environment.Names[0]
            : _environment.Names[0];
        return IPAddress.TryParse(host, out IPAddress? address) && address.AddressFamily == AddressFamily.InterNetworkV6
            ? $"https://[{host}]:{Port}"
            : $"https://{host}:{Port}";
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if(_isDisposed) return;

            _isDisposed = true;
            _disposed.Cancel();
            _disposed.Dispose();
            _loader.Dispose();
        }
    }

    // The addresses are only determined if no name fits.
    private IEnumerable<string> FindHosts(string? requestedHost)
    {
        if(requestedHost?.Trim('[', ']') is { Length: > 0 } requested && !IsLocal(requested)) yield return requested;

        foreach (string name in _environment.Names.Where(name => !IsLocal(name))) yield return name;

        foreach (IPAddress address in _environment.GetAddresses().Where(address => PrivateNetworks.Contains(address) && !IPAddress.IsLoopback(address))) yield return address.ToString();

        static bool IsLocal(string host) => string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) || (IPAddress.TryParse(host, out IPAddress? address) && IPAddress.IsLoopback(address));
    }

    private HttpsResult Change(Func<HttpsResult> change, bool isPossibleIfFixed = false)
    {
        lock (_lock)
        {
            if(_start.IsFixed && !isPossibleIfFixed) return HttpsResult.Rejected("Die Einstellungen stehen in der Konfiguration des Servers und lassen sich nur dort ändern.");

            if(_isRestarting) return HttpsResult.Rejected("CelloManager startet gerade neu.");

            try
            {
                return change();
            }
            catch (HttpsException exception)
            {
                return HttpsResult.Rejected(exception.Message, exception.Field);
            }
            catch (Exception exception)
            {
                LogUnexpected(exception);
                return HttpsResult.Rejected(Unexpected);
            }
        }
    }

    private StoredHttpsSettings CreateSettings(HttpsInput input)
    {
        // While HTTPS is off, nobody has decided about HTTP.
        bool allowHttp = !_settings.IsEnabled || _settings.AllowHttp;
        if(CleanPath(input.CertificateFile) is not { } file) return new StoredHttpsSettings(IsEnabled: true, input.Port, AllowHttp: allowHttp);

        string? password = input.KeepPassword ? _settings.Password : input.Password;
        return new StoredHttpsSettings(IsEnabled: true, input.Port, file, CleanPath(input.KeyFile), string.IsNullOrEmpty(password) ? null : password, allowHttp);

        // Windows puts a copied path into quotation marks.
        static string? CleanPath(string? path) => path?.Trim(' ', '"') is { Length: > 0 } cleaned && !string.IsNullOrWhiteSpace(cleaned) ? cleaned : null;
    }

    private void Validate(StoredHttpsSettings settings)
    {
        if(settings.Port is < 1 or > 65535) throw new HttpsException("Bitte einen Port von 1 bis 65535 angeben.", HttpsField.Port);

        if(_environment.HttpPorts.Contains(settings.Port)) throw new HttpsException("Dieser Port wird bereits für HTTP verwendet.", HttpsField.Port);

        if(settings.CertificateFile is null) return;

        RequireFullPath(settings.CertificateFile, HttpsField.CertificateFile);
        if(settings.KeyFile is not null) RequireFullPath(settings.KeyFile, HttpsField.KeyFile);

        using X509Certificate2 certificate = ServerCertificate.Read(settings).Certificate;
        if(certificate.End <= _timeProvider.GetUtcNow()) throw new HttpsException("Das Zertifikat ist abgelaufen.", HttpsField.CertificateFile);

        static void RequireFullPath(string path, HttpsField field)
        {
            if(!Path.IsPathFullyQualified(path)) throw new HttpsException("Bitte den vollständigen Pfad auf dem Server-PC angeben.", field);
        }
    }

    private HttpsResult Apply(StoredHttpsSettings settings, bool isNew)
    {
        bool restarts = _environment.CanRestart && ChangesEndpoint(settings);
        IDisposable? work = null;
        if(restarts && !_backgroundWork.TryBeginAlone(BackgroundWorkKind.Restart, out work, out _))
        {
            return HttpsResult.Rejected("Im Hintergrund läuft gerade ein Update oder die Datenbankpflege. Bitte später erneut versuchen.");
        }

        try
        {
            _start.Files.WriteSettings(settings);
        }
        catch (Exception exception)
        {
            work?.Dispose();
            if(exception is IOException or UnauthorizedAccessException) throw new HttpsException(FolderProblem, innerException: exception);

            throw;
        }

        (_settings, _isChanged, _isRestarting) = (settings, true, restarts);
        _logger.LogInformation(new EventId(15003, "HttpsSettingsChanged"), "The settings of HTTPS were changed to {Settings}", settings.WithoutPassword());
        Load(isNew);
        Publish();

        // The registered work never ends, so that nothing else begins until the end of the process.
        if(restarts) _ = RestartSoon();
        return HttpsResult.Done;
    }

    private async Task RestartSoon()
    {
        try
        {
            await Task.Delay(RestartDelay, _timeProvider, _disposed.Token).ConfigureAwait(false);
            _restart.Restart();
        }
        catch (OperationCanceledException)
        {
            // The server ends anyway.
        }
    }

    // The options ask before these changes, so only they may restart the server by themselves.
    private bool ChangesEndpoint(StoredHttpsSettings settings) => settings.IsEnabled != IsActive || (IsActive && settings.Port != Port);

    private bool NeedsRestart(StoredHttpsSettings settings) => ChangesEndpoint(settings) || _start.Problem is not null;

    private void Load(bool isNew)
    {
        if(!IsActive || _start.Problem is not null) return;

        try
        {
            if(!_isProtected)
            {
                _start.Files.Protect();
                _isProtected = true;
            }

            _loaded = _loader.Load(_settings, isNew);
            _loadProblem = _loaded.Problem;
        }
        catch (HttpsException exception)
        {
            (_loaded, _loadProblem) = (null, exception.Message);
        }
        catch (Exception exception)
        {
            if(!string.Equals(_loadProblem, Unexpected, StringComparison.Ordinal)) LogUnexpected(exception);
            if(isNew) _loaded = null;
            _loadProblem = Unexpected;
        }
    }

    // Only the type, because the text could contain a part of a file.
    private void LogUnexpected(Exception exception)
        => _logger.LogError(new EventId(15004, "HttpsUnexpectedFailure"), "HTTPS failed unexpectedly with {ExceptionType}", exception.GetType().FullName);

    private void Publish()
    {
        HttpsStatus status = CreateStatus();
        LogProblem(status);
        if(_publishedHttpAccess != IsHttpAllowed)
        {
            _publishedHttpAccess = IsHttpAllowed;
            Access.Change(_publishedHttpAccess);
        }

        _status.OnNext(status);
    }

    private void LogProblem(HttpsStatus status)
    {
        if(string.Equals(status.Problem, _loggedProblem, StringComparison.Ordinal)) return;

        _loggedProblem = status.Problem;
        if(status.Problem is null or Loading) return;

        _logger.Log(status.State == HttpsState.Faulted ? LogLevel.Error : LogLevel.Warning, new EventId(15000, "HttpsProblem"), "HTTPS: {Problem}", status.Problem);
    }

    private HttpsStatus CreateStatus()
        => new(
            GetState(),
            _settings.WithoutPassword(),
            IsActive ? GetAddress() : null,
            IsActive ? _portProblem ?? _start.Problem ?? _loadProblem : null,
            _loaded?.Info,
            GetExpiry(),
            _start.IsFixed,
            _environment.CanRestart,
            GetRestart());

    private HttpsState GetState()
    {
        if(!IsActive) return HttpsState.Off;

        return _portProblem is null && _loaded is not null ? HttpsState.Running : HttpsState.Faulted;
    }

    private HttpsRestart GetRestart()
    {
        if(_isRestarting) return HttpsRestart.Running;

        return _isChanged && NeedsRestart(_settings) ? HttpsRestart.ByHand : HttpsRestart.None;
    }

    private HttpsExpiry? GetExpiry()
    {
        if(_loaded is not { } loaded) return null;

        DateTimeOffset now = _timeProvider.GetUtcNow();
        if(loaded.Root is { } root && IsSoon(root.End)) return new HttpsExpiry(root.End, root.End <= now, IsRoot: true);

        // The certificate of CelloManager is renewed by itself, unless there is a problem.
        return IsSoon(loaded.Info.ExpiresAt) && (!loaded.Info.IsGenerated || _loadProblem is not null)
            ? new HttpsExpiry(loaded.Info.ExpiresAt, loaded.Info.ExpiresAt <= now, IsRoot: false)
            : null;

        bool IsSoon(DateTimeOffset end) => end - now <= CertificateLoader.WarningTime;
    }
}
