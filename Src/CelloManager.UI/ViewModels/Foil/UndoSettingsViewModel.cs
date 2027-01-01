using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.StockHistory;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>The time within which the opposite booking takes a booking back.</summary>
public sealed partial class UndoSettingsViewModel : ViewModelBase
{
    private readonly IStockHistoryManager _stockHistoryManager;

    // The value on which the input is based; a difference means unsaved input.
    private int? _loaded;

    public UndoSettingsViewModel(ErrorDispatcher errorDispatcher, IStockHistoryManager stockHistoryManager)
        : base(errorDispatcher)
    {
        _stockHistoryManager = stockHistoryManager;

        _errorHelper = this.WhenAnyValue(m => m.Minutes, m => m.IsLoaded, GetError)
                           .ToProperty(this, t => t.Error)
                           .DisposeWith(CompositeDisposable);
        this.WhenAnyValue(m => m.Minutes).Subscribe(_ => Message = null).DisposeWith(CompositeDisposable);
        _ = SaveCommand.DisposeWith(CompositeDisposable);
        stockHistoryManager.Settings.ObserveOnUserInterface().Subscribe(Receive).DisposeWith(CompositeDisposable);
    }

    [Reactive]
    public partial int? Minutes { get; set; }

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
        if(Minutes is not { } minutes)
        {
            return;
        }

        try
        {
            if(await _stockHistoryManager.SaveSettings(new UndoSettings(minutes)).ConfigureAwait(true) is { } error)
            {
                Rejection = error.Message;
                return;
            }

            _loaded = minutes;
            Message = "Die Zeit für Rücknahmen wurde gespeichert.";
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
            m => m.Minutes,
            (isLoaded, minutes) => isLoaded && minutes is { } value && new UndoSettings(value).FindProblem() is null);

    // Another browser may save at any time, which must not discard what is being typed here.
    private void Receive(UndoSettings settings)
    {
        if(_loaded is not null && Minutes != _loaded)
        {
            return;
        }

        _loaded = settings.Minutes;
        Minutes = settings.Minutes;
        IsLoaded = true;
    }

    private static string? GetError(int? minutes, bool isLoaded)
    {
        if(!isLoaded)
        {
            return null;
        }

        return minutes is { } value ? new UndoSettings(value).FindProblem() : "Bitte einen Wert eingeben.";
    }
}
