using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Updates;
using Flare.Abstractions;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Updates;

/// <summary>Announces updates on every page and loads the interface again when the server has another version.</summary>
public sealed partial class UpdateNoticeViewModel : ViewModelBase
{
    private static readonly string ClientVersion = typeof(UpdateNoticeViewModel).Assembly.GetName().Version!.ToString(3);

    private readonly IPageReloader _reloader;
    private readonly ISnackbarService _snackbarService;

    public UpdateNoticeViewModel(ErrorDispatcher errorDispatcher, IUpdateManager updateManager, IPageReloader reloader, ISnackbarService snackbarService)
        : base(errorDispatcher)
    {
        _reloader = reloader;
        _snackbarService = snackbarService;
        _statusHelper = updateManager.Status
                                     .ObserveOnUserInterface()
                                     .ToProperty(this, t => t.Status)
                                     .DisposeWith(CompositeDisposable);

        _ = ReloadCommand.DisposeWith(CompositeDisposable);
        updateManager.Status
                     .ObserveOnUserInterface()
                     .Select(status => status.InstalledVersion)
                     .DistinctUntilChanged(StringComparer.Ordinal)
                     .Select(version => Observable.FromAsync(() => TryCompare(version)))
                     .Concat()
                     .Subscribe()
                     .DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial UpdateStatus? Status { get; }

    /// <summary>The page has files of another version, and an automatic reload is not possible or did not help.</summary>
    [Reactive]
    public partial bool NeedsReload { get; private set; }

    public string? StepText => Status is null ? null : UpdateStepText.Describe(Status);

    public string? AvailableText => Status?.Available is { } release ? $"Version {release.Version} von CelloManager ist verfügbar." : null;

    [ReactiveCommand]
    private async Task Reload()
    {
        try
        {
            await _reloader.Reload().ConfigureAwait(true);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private async Task TryCompare(string serverVersion)
    {
        try
        {
            await Compare(serverVersion).ConfigureAwait(true);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
            NeedsReload = !string.Equals(serverVersion, ClientVersion, StringComparison.Ordinal);
        }
    }

    private async Task Compare(string serverVersion)
    {
        string? remembered = await _reloader.GetRememberedVersion().ConfigureAwait(true);
        bool isSame = string.Equals(serverVersion, ClientVersion, StringComparison.Ordinal);
        if(isSame)
        {
            NeedsReload = false;
            if(string.Equals(remembered, ClientVersion, StringComparison.Ordinal))
            {
                await _reloader.Forget().ConfigureAwait(true);
                _snackbarService.Show($"CelloManager wurde auf Version {ClientVersion} aktualisiert.", SnackbarSeverity.Success);
            }

            return;
        }

        // Reloading again for the same version would never end.
        if(string.Equals(remembered, serverVersion, StringComparison.Ordinal) || !await _reloader.Remember(serverVersion).ConfigureAwait(true))
        {
            NeedsReload = true;
            return;
        }

        await _reloader.Reload().ConfigureAwait(true);
    }
}
