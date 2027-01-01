using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>How long completed jobs are kept. Every browser can change it.</summary>
public sealed partial class JobRetentionViewModel : ViewModelBase
{
    private readonly IJobManager _jobManager;

    // The value on which the input is based; a difference means unsaved input.
    private int? _loaded;

    // The value whose consequences the confirmation names.
    private int _asked;

    public JobRetentionViewModel(ErrorDispatcher errorDispatcher, IJobManager jobManager)
        : base(errorDispatcher)
    {
        _jobManager = jobManager;

        _errorHelper = this.WhenAnyValue(m => m.Months, m => m.IsLoaded, GetError)
                           .ToProperty(this, t => t.Error)
                           .DisposeWith(CompositeDisposable);
        this.WhenAnyValue(m => m.Months).Subscribe(_ => Message = null).DisposeWith(CompositeDisposable);
        _ = SaveCommand.DisposeWith(CompositeDisposable);
        _ = ConfirmSaveCommand.DisposeWith(CompositeDisposable);
        _ = CancelSaveCommand.DisposeWith(CompositeDisposable);
        jobManager.Retention.ObserveOnUserInterface().Subscribe(Receive).DisposeWith(CompositeDisposable);
    }

    [Reactive]
    public partial int? Months { get; set; }

    /// <summary>False until the server has sent the setting; saving before would overwrite it.</summary>
    [Reactive]
    public partial bool IsLoaded { get; private set; }

    [Reactive]
    public partial string? Message { get; private set; }

    /// <summary>The reason why the server rejected the input.</summary>
    [Reactive]
    public partial string? Rejection { get; private set; }

    [Reactive]
    public partial bool IsConfirmationOpen { get; set; }

    [Reactive]
    public partial string? Confirmation { get; private set; }

    [ObservableAsProperty]
    public partial string? Error { get; }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        Rejection = null;
        if(Months is not { } months)
        {
            return;
        }

        try
        {
            int count = await _jobManager.CountExpiring(new JobRetention(months)).ConfigureAwait(true);
            if(count == 0)
            {
                await Store(months).ConfigureAwait(true);
                return;
            }

            _asked = months;
            Confirmation = GetConfirmation(count);
            IsConfirmationOpen = true;
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    [ReactiveCommand]
    private async Task ConfirmSave()
    {
        IsConfirmationOpen = false;
        try
        {
            await Store(_asked).ConfigureAwait(true);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    [ReactiveCommand]
    private void CancelSave() => IsConfirmationOpen = false;

    private async Task Store(int months)
    {
        ErrorMessage? rejection = await _jobManager.SaveRetention(new JobRetention(months)).ConfigureAwait(true);
        if(rejection is not null)
        {
            Rejection = rejection.Message;
            return;
        }

        _loaded = months;
        Message = "Die Frist wurde gespeichert.";
    }

    // Uses the input itself, because the error is updated by a separate subscription.
    private IObservable<bool> CanSave()
        => this.WhenAnyValue(
            m => m.IsLoaded,
            m => m.Months,
            (isLoaded, months) => isLoaded && months is { } value && new JobRetention(value).FindProblem() is null);

    // Another browser may save at any time, which must not discard what is being typed here.
    private void Receive(JobRetention retention)
    {
        if(_loaded is not null && Months != _loaded)
        {
            return;
        }

        _loaded = retention.Months;
        Months = retention.Months;
        IsLoaded = true;
    }

    private static string GetConfirmation(int count)
    {
        string expired = count == 1 ? "ist 1 abgeschlossener Auftrag" : $"sind {count} abgeschlossene Aufträge";
        string deleted = count == 1 ? "ihn" : "sie";
        return $"Mit dieser Frist {expired} abgelaufen. Der Server löscht {deleted} dann endgültig.";
    }

    private static string? GetError(int? months, bool isLoaded)
    {
        if(!isLoaded)
        {
            return null;
        }

        return months is { } value ? new JobRetention(value).FindProblem() : "Bitte einen Wert eingeben.";
    }
}
