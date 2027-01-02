using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>The surcharge for waste that is added to the consumption of all jobs. Every browser can change it.</summary>
public sealed partial class JobConsumptionViewModel : ViewModelBase
{
    private readonly IJobManager _jobManager;

    // The value on which the input is based; a difference means unsaved input.
    private decimal? _loaded;

    public JobConsumptionViewModel(ErrorDispatcher errorDispatcher, IJobManager jobManager)
        : base(errorDispatcher)
    {
        _jobManager = jobManager;

        _errorHelper = this.WhenAnyValue(m => m.WastePercent, m => m.IsLoaded, GetError)
                           .ToProperty(this, t => t.Error)
                           .DisposeWith(CompositeDisposable);
        this.WhenAnyValue(m => m.WastePercent).Subscribe(_ => Message = null).DisposeWith(CompositeDisposable);
        _ = SaveCommand.DisposeWith(CompositeDisposable);
        jobManager.Consumption.ObserveOnUserInterface().Subscribe(Receive).DisposeWith(CompositeDisposable);
    }

    [Reactive]
    public partial decimal? WastePercent { get; set; }

    /// <summary>False until the server has sent the setting; saving before would overwrite it.</summary>
    [Reactive]
    public partial bool IsLoaded { get; private set; }

    [Reactive]
    public partial string? Message { get; private set; }

    /// <summary>The reason why the server rejected the input.</summary>
    [Reactive]
    public partial string? Rejection { get; private set; }

    [ObservableAsProperty]
    public partial string? Error { get; }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        Rejection = null;
        if(WastePercent is not { } waste)
        {
            return;
        }

        try
        {
            ErrorMessage? rejection = await _jobManager.SaveConsumption(new ConsumptionSettings(waste)).ConfigureAwait(true);
            if(rejection is not null)
            {
                Rejection = rejection.Message;
                return;
            }

            _loaded = waste;
            Message = "Der Zuschlag wurde gespeichert.";
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    // Uses the input itself, because the error is updated by a separate subscription.
    private IObservable<bool> CanSave()
        => this.WhenAnyValue(
            m => m.IsLoaded,
            m => m.WastePercent,
            (isLoaded, waste) => isLoaded && waste is { } value && new ConsumptionSettings(value).FindProblem() is null);

    // Another browser may save at any time, which must not discard what is being typed here.
    private void Receive(ConsumptionSettings settings)
    {
        if(_loaded is not null && WastePercent != _loaded)
        {
            return;
        }

        _loaded = settings.WastePercent;
        WastePercent = settings.WastePercent;
        IsLoaded = true;
    }

    private static string? GetError(decimal? waste, bool isLoaded)
    {
        if(!isLoaded)
        {
            return null;
        }

        return waste is { } value ? new ConsumptionSettings(value).FindProblem() : "Bitte einen Wert eingeben.";
    }
}
