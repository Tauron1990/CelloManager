using System.Globalization;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Updates;

public sealed partial class UpdateViewModel : ViewModelBase
{
    private readonly IUpdateManager _updateManager;

    public UpdateViewModel(ErrorDispatcher errorDispatcher, IUpdateManager updateManager)
        : base(errorDispatcher)
    {
        _updateManager = updateManager;
        _statusHelper = updateManager.Status
                                     .ObserveOnUserInterface()
                                     .ToProperty(this, t => t.Status)
                                     .DisposeWith(CompositeDisposable);

        _ = CheckCommand.DisposeWith(CompositeDisposable);
        _ = AskCommand.DisposeWith(CompositeDisposable);
        _ = CancelCommand.DisposeWith(CompositeDisposable);
        _ = ConfirmCommand.DisposeWith(CompositeDisposable);
    }

    /// <summary>Null until the server has sent its state. All texts below are derived from it.</summary>
    [ObservableAsProperty]
    public partial UpdateStatus? Status { get; }

    [Reactive]
    public partial bool IsConfirmationOpen { get; set; }

    /// <summary>The reason why the server did not start the installation.</summary>
    [Reactive]
    public partial string? Rejection { get; private set; }

    public string? InstalledText => Status is null ? null : $"Installierte Version: {Status.InstalledVersion}";

    public string? LastCheckText => Status switch
    {
        null => null,
        { LastCheck: { } time } => $"Letzte Prüfung: {FormatTime(time)}",
        _ => "Noch nicht geprüft",
    };

    public bool IsLastUpdateFailed => Status?.LastUpdate?.Failure is not null;

    public string? LastUpdateText => Status?.LastUpdate switch
    {
        null => null,
        { Failure: null } update => $"Version {update.Version} wurde am {FormatTime(update.Time)} erfolgreich installiert.",
        { } update => $"Das Update auf Version {update.Version} ist am {FormatTime(update.Time)} fehlgeschlagen. {update.Failure} "
                    + "CelloManager läuft mit der vorherigen Version und den Daten von vor dem Update.",
    };

    public string? CheckErrorText => Status?.CheckError is { } error ? $"Die letzte Prüfung ist fehlgeschlagen. {error}" : null;

    public bool IsUpToDate => Status is { LastCheck: not null, CheckError: null, Available: null };

    public string? StepText => Status is null ? null : UpdateStepText.Describe(Status);

    /// <summary>Only the download has a known progress.</summary>
    public double? StepProgress => Status is { Step: UpdateStep.Downloading } ? Status.Progress : null;

    public string? InstallErrorText => Rejection ?? Status?.InstallError;

    public string? AvailableText => Status?.Available is { } release
        ? $"Version {release.Version} vom {release.PublishedAt.ToLocalTime().ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)} ist verfügbar."
        : null;

    public string? Notes => Status?.Available?.Notes;

    public string? ObstacleText => Status is not { Available: not null }
        ? null
        : Status.Obstacle switch
        {
            UpdateObstacle.NotStartedByScript => $"CelloManager kann sich nicht selbst aktualisieren, weil es nicht mit „{Status.StartScriptName}“ gestartet wurde. "
                                               + "Bitte CelloManager damit neu starten oder die neue Version von Hand installieren.",
            UpdateObstacle.StartScriptOutdated => "Diese Version braucht ein neueres Startskript und muss deshalb von Hand installiert werden. Die Schritte stehen in der Datei LIESMICH.txt.",
            _ => null,
        };

    public string? DownloadPage => ObstacleText is null ? null : Status?.Available?.PageUrl;

    public bool CanInstall => Status is { Available: not null, Obstacle: UpdateObstacle.None, Step: UpdateStep.None };

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand]
    private async Task Check()
    {
        try
        {
            await _updateManager.Check().ConfigureAwait(true);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    [ReactiveCommand]
    private void Ask()
    {
        Rejection = null;
        IsConfirmationOpen = true;
    }

    [ReactiveCommand]
    private void Cancel() => IsConfirmationOpen = false;

    [ReactiveCommand]
    private async Task Confirm()
    {
        IsConfirmationOpen = false;
        try
        {
            ErrorMessage? error = await _updateManager.Install().ConfigureAwait(true);
            Rejection = error?.Message;
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private static string FormatTime(DateTimeOffset time) => time.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
}
