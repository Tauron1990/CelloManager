using System.Reactive.Linq;
using CelloManager.UI.ViewModels.Feedback;
using ColloManager.Services;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Https;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Https;

/// <summary>The state of HTTPS for everybody and its settings for the PC of the server.</summary>
public sealed partial class HttpsViewModel : ViewModelBase
{
    private readonly IHttpsManager _httpsManager;
    private readonly IFeedbackManager _feedbackManager;

    public HttpsViewModel(ErrorDispatcher errorDispatcher, IHttpsManager httpsManager, IFeedbackManager feedbackManager)
        : base(errorDispatcher)
    {
        _httpsManager = httpsManager;
        _feedbackManager = feedbackManager;
        AllowHttp = true;
        ResetInput();

        _ = SubmitCommand.DisposeWith(CompositeDisposable);
        _ = EditCommand.DisposeWith(CompositeDisposable);
        _ = CancelEditCommand.DisposeWith(CompositeDisposable);
        _ = TurnOffCommand.DisposeWith(CompositeDisposable);
        _ = CreateRootCommand.DisposeWith(CompositeDisposable);
        _ = ConfirmCommand.DisposeWith(CompositeDisposable);
        _ = CancelQuestionCommand.DisposeWith(CompositeDisposable);

        this.WhenAnyValue(m => m.IsOwnFile, m => m.CertificateFile, m => m.KeyFile, m => m.Password, m => m.Port)
            .Subscribe(_ => Rejection = null)
            .DisposeWith(CompositeDisposable);

        // However the question was closed, the switch shows the state of the server again.
        this.WhenAnyValue(m => m.IsQuestionOpen).Where(isOpen => !isOpen).Subscribe(_ => ResetSwitch()).DisposeWith(CompositeDisposable);
        httpsManager.Status.ObserveOnUserInterface().Subscribe(Receive).DisposeWith(CompositeDisposable);
    }

    /// <summary>The state of the server; null until it has arrived. All texts below are derived from it.</summary>
    [Reactive]
    public partial HttpsStatus? Status { get; private set; }

    /// <summary>What this browser may do; null while it is unknown.</summary>
    [Reactive]
    public partial FeedbackAccess? Access { get; private set; }

    /// <summary>Whether the form is open although HTTPS is already turned on.</summary>
    [Reactive]
    public partial bool IsEditing { get; private set; }

    [Reactive]
    public partial bool IsOwnFile { get; set; }

    [Reactive]
    public partial string? CertificateFile { get; set; }

    [Reactive]
    public partial string? KeyFile { get; set; }

    [Reactive]
    public partial string? Password { get; set; }

    [Reactive]
    public partial int? Port { get; set; }

    /// <summary>The position of the switch, which differs from the state of the server while the question is open.</summary>
    [Reactive]
    public partial bool AllowHttp { get; private set; }

    /// <summary>Stays after closing, because the dialog fades out with its text.</summary>
    [Reactive]
    public partial HttpsQuestion? Question { get; private set; }

    [Reactive]
    public partial bool IsQuestionOpen { get; set; }

    /// <summary>The answer of the server to the last change if it was not made.</summary>
    [Reactive]
    public partial HttpsResult? Rejection { get; private set; }

    public string? StateText => Status is { } status ? HttpsTexts.DescribeState(status.State) : null;

    public string? Address => Status?.Address;

    public string? CertificateText => Status is { } status ? HttpsTexts.DescribeCertificate(status) : null;

    public string? FileText => ShownSettings?.CertificateFile is { } file ? $"Datei: {file}" : null;

    public string? KeyFileText => ShownSettings?.KeyFile is { } file ? $"Schlüsseldatei: {file}" : null;

    public string? PasswordText => ShownSettings is { HasPassword: true } ? "Passwort: gesetzt" : null;

    public string? RestartText => Status is { } status ? HttpsTexts.DescribeRestart(status.Restart) : null;

    public string? Problem => Status?.Problem;

    public bool IsFaulted => Status is { State: HttpsState.Faulted };

    public string? UncoveredText => HttpsTexts.DescribeUncoveredNames(Status?.Certificate);

    /// <summary>Fingerprint of the root certificate; null if there is none to install.</summary>
    public string? RootSha1 => Status?.Certificate?.RootSha1 is { } digits ? HttpsGuide.FormatFingerprint(digits) : null;

    public string? RootSha256 => Status?.Certificate?.RootSha256 is { } digits ? HttpsGuide.FormatFingerprint(digits) : null;

    public string? LockText => Status is { } status ? HttpsTexts.DescribeLock(status.IsFixed, Access) : null;

    public bool IsFormVisible => CanChange && (IsEditing || !IsEnabled);

    public bool IsSwitchVisible => CanChange && IsEnabled;

    public bool IsSwitchDisabled => Status is not { State: HttpsState.Running } and not { Settings.AllowHttp: false };

    public bool AreActionsVisible => CanChange && IsEnabled && !IsEditing;

    /// <summary>Also possible with fixed settings and while HTTPS is faulted, because a damaged root certificate is replaced this way.</summary>
    public bool CanCreateRoot
        => Access == FeedbackAccess.ServerPc
        && Status is { State: not HttpsState.Off, Restart: not HttpsRestart.Running, Settings: { IsEnabled: true, CertificateFile: null } };

    public string SubmitText => IsEnabled ? "Speichern" : "HTTPS einschalten";

    public string? PortError
        => Port switch
        {
            null => "Bitte einen Port eingeben.",
            < 1 or > 65535 => "Bitte einen Port von 1 bis 65535 angeben.",
            _ => GetRejection(HttpsField.Port),
        };

    public string? CertificateFileError => GetRejection(HttpsField.CertificateFile);

    public string? KeyFileError => GetRejection(HttpsField.KeyFile);

    public string? PasswordError => GetRejection(HttpsField.Password);

    public string? PasswordHint => IsPasswordStored ? "Gesetzt. Leer lassen, um es beizubehalten." : null;

    /// <summary>A rejection without a visible field to which it belongs.</summary>
    public string? GeneralRejection
        => Rejection is { } rejection && !(IsFormVisible && (rejection.Field == HttpsField.Port || (IsOwnFile && rejection.Field != HttpsField.None))) ? rejection.Reason : null;

    private bool IsEnabled => Status is { Settings.IsEnabled: true };

    private bool CanChange => Access == FeedbackAccess.ServerPc && Status is { IsFixed: false, Restart: not HttpsRestart.Running };

    // While HTTPS is off, the form shows them already.
    private HttpsSettings? ShownSettings => Status is { } status && (status.Settings.IsEnabled || status.IsFixed) ? status.Settings : null;

    // The stored password belongs to the stored file.
    private bool IsPasswordStored => Status is { Settings: { HasPassword: true, CertificateFile: { } file } } && string.Equals(file, CleanPath(CertificateFile), StringComparison.Ordinal);

    /// <summary>Called whenever the options are opened. The answer about the access can differ with every visit.</summary>
    public async Task Open()
    {
        IsQuestionOpen = false;
        CancelEdit();
        try
        {
            Access = await _feedbackManager.GetAccess().ConfigureAwait(true);
        }
        catch (Exception error)
        {
            Access = null;
            ErrorDispatcher.Send(error);
        }
    }

    /// <summary>Called by the switch. Only closing HTTP needs a question.</summary>
    public async Task ChangeAllowHttp(bool isAllowed)
    {
        AllowHttp = isAllowed;
        if(!isAllowed)
        {
            Ask(new HttpsQuestion(
                "HTTP für andere Rechner abschalten?",
                "Geöffnete Seiten an anderen Rechnern verlieren sofort die Verbindung, und nicht gespeicherte Eingaben gehen dort verloren. Die bisherige Adresse zeigt danach nur noch einen Hinweis auf die neue. Dieser PC ist nicht betroffen.",
                "Abschalten",
                () => _httpsManager.SetAllowHttp(isAllowed: false)));
            return;
        }

        await Send(() => _httpsManager.SetAllowHttp(isAllowed: true)).ConfigureAwait(true);
        ResetSwitch();
    }

    [ReactiveCommand(CanExecute = nameof(CanSubmit))]
    private async Task Submit()
    {
        if(Port is not { } port) return;

        HttpsInput input = CreateInput(port);
        string consequences = $"{HttpsTexts.DescribeNeededRestart(Status is { CanRestart: true })} {HttpsTexts.DescribeFirewall(port)}";
        if(!IsEnabled) Ask(new HttpsQuestion("HTTPS einschalten?", consequences, "Einschalten", () => TurnOn(input)));
        else if(port != Status?.Settings.Port) Ask(new HttpsQuestion("Port von HTTPS ändern?", consequences, "Ändern", () => TurnOn(input)));
        else await Send(() => TurnOn(input)).ConfigureAwait(true);
    }

    [ReactiveCommand]
    private void Edit()
    {
        ResetInput();
        Rejection = null;
        IsEditing = true;
    }

    [ReactiveCommand]
    private void CancelEdit()
    {
        IsEditing = false;
        ResetInput();
        Rejection = null;
    }

    [ReactiveCommand]
    private void TurnOff()
        => Ask(new HttpsQuestion(
            "HTTPS ausschalten?",
            $"Andere Rechner dürfen danach wieder HTTP verwenden, und die Adresse mit „https://“ funktioniert nicht mehr. {HttpsTexts.DescribeNeededRestart(Status is { CanRestart: true })}",
            "Ausschalten",
            _httpsManager.TurnOff));

    [ReactiveCommand]
    private void CreateRoot()
        => Ask(new HttpsQuestion("Neues Stammzertifikat erstellen?", "Danach sind alle PCs neu einzurichten. Bis dahin warnen ihre Browser.", "Neu erstellen", _httpsManager.CreateRootCertificate));

    [ReactiveCommand]
    private async Task Confirm()
    {
        IsQuestionOpen = false;
        if(Question is { } question) await Send(question.Change).ConfigureAwait(true);
    }

    [ReactiveCommand]
    private void CancelQuestion() => IsQuestionOpen = false;

    private IObservable<bool> CanSubmit()
        => this.WhenAnyValue(
            m => m.Port,
            m => m.IsOwnFile,
            m => m.CertificateFile,
            (port, isOwnFile, file) => port is >= 1 and <= 65535 && (!isOwnFile || CleanPath(file) is not null));

    private void Ask(HttpsQuestion question)
    {
        Rejection = null;
        Question = question;
        IsQuestionOpen = true;
    }

    private async Task<HttpsResult> TurnOn(HttpsInput input)
    {
        HttpsResult result = await _httpsManager.TurnOn(input).ConfigureAwait(true);
        if(result.Outcome != HttpsOutcome.Done) return result;

        // Also removes the password.
        IsEditing = false;
        ResetInput();
        return result;
    }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task Send(Func<Task<HttpsResult>> change)
    {
        Rejection = null;
        try
        {
            HttpsResult result = await change().ConfigureAwait(true);
            Rejection = result.Outcome switch
            {
                HttpsOutcome.Done => null,
                HttpsOutcome.Forbidden => HttpsResult.Rejected(FeedbackTexts.ForbiddenMessage),
                _ => result,
            };
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private HttpsInput CreateInput(int port)
    {
        if(!IsOwnFile) return new HttpsInput(port);

        bool keepsPassword = IsPasswordStored && string.IsNullOrEmpty(Password);
        return new HttpsInput(port, CleanPath(CertificateFile), CleanPath(KeyFile), string.IsNullOrEmpty(Password) ? null : Password, keepsPassword);
    }

    private string? GetRejection(HttpsField field) => Rejection is { } rejection && rejection.Field == field ? rejection.Reason : null;

    private void ResetSwitch() => AllowHttp = Status?.Settings.AllowHttp ?? true;

    private void ResetInput()
    {
        HttpsSettings settings = Status?.Settings ?? new HttpsSettings();
        IsOwnFile = settings.CertificateFile is not null;
        CertificateFile = settings.CertificateFile;
        KeyFile = settings.KeyFile;
        Password = null;
        Port = settings.Port;
    }

    private void Receive(HttpsStatus status)
    {
        // Another browser may change the settings at any time, which must not discard what is being entered here.
        bool isInputOutdated = Status is null || (Status.Settings != status.Settings && !IsEditing && !HasInput(Status.Settings));
        Status = status;
        if(isInputOutdated) ResetInput();
        if(!IsQuestionOpen) ResetSwitch();
    }

    private bool HasInput(HttpsSettings settings)
        => Port != settings.Port
        || IsOwnFile != (settings.CertificateFile is not null)
        || !string.Equals(CleanPath(CertificateFile), settings.CertificateFile, StringComparison.Ordinal)
        || !string.Equals(CleanPath(KeyFile), settings.KeyFile, StringComparison.Ordinal)
        || !string.IsNullOrEmpty(Password);

    // Windows puts a copied path into quotation marks.
    private static string? CleanPath(string? path) => path?.Trim(' ', '"') is { Length: > 0 } cleaned ? cleaned : null;
}
