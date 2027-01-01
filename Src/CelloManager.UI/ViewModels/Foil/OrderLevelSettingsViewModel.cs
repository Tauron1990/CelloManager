using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.Orders;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

public sealed partial class OrderLevelSettingsViewModel : ViewModelBase
{
    private readonly IOrderLevelManager _orderLevelManager;

    // The levels on which the input is based; a difference means unsaved input.
    private OrderLevelSettings? _loaded;

    public OrderLevelSettingsViewModel(ErrorDispatcher errorDispatcher, IOrderLevelManager orderLevelManager)
        : base(errorDispatcher)
    {
        _orderLevelManager = orderLevelManager;

        ChangedLevels().Subscribe(ReviewInput).DisposeWith(CompositeDisposable);
        DisposeCommands();
        orderLevelManager.Settings.ObserveOnUserInterface().Subscribe(Receive).DisposeWith(CompositeDisposable);
    }

    [Reactive]
    public partial ImmutableList<OrderLevelViewModel> Levels { get; private set; } = [];

    /// <summary>False until the server has sent the levels; saving before would overwrite them.</summary>
    [Reactive]
    public partial bool IsLoaded { get; private set; }

    [Reactive]
    public partial string? Message { get; private set; }

    /// <summary>The reason why the server rejected the input.</summary>
    [Reactive]
    public partial string? Rejection { get; private set; }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if(!disposing)
        {
            return;
        }

        foreach (OrderLevelViewModel level in Levels)
        {
            level.Dispose();
        }
    }

    [ReactiveCommand(CanExecute = nameof(CanAdd))]
    private void Add()
        => Levels = Levels.Add(new OrderLevelViewModel(null, null, isFixed: false, ErrorDispatcher));

    [ReactiveCommand]
    private void Remove(OrderLevelViewModel level)
    {
        Levels = Levels.Remove(level);
        level.Dispose();
    }

    [ReactiveCommand(CanExecute = nameof(CanEnterDefaults))]
    private void EnterDefaults() => Show(OrderLevelSettings.Default);

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        Rejection = null;
        Levels = [.. Levels.OrderBy(level => level.MinNeed)];
        if(ReadInput() is not { } settings)
        {
            return;
        }

        try
        {
            if(await _orderLevelManager.SaveSettings(settings).ConfigureAwait(true) is { } error)
            {
                Rejection = error.Message;
                return;
            }

            _loaded = settings;
            Message = "Die Bestellstufen wurden gespeichert.";
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private IObservable<bool> CanAdd()
        => this.WhenAnyValue(
            m => m.IsLoaded,
            m => m.Levels,
            (isLoaded, levels) => isLoaded && levels.Count < OrderLevelSettings.MaxLevels);

    private IObservable<bool> CanEnterDefaults() => this.WhenAnyValue(m => m.IsLoaded);

    // Uses the input itself, because the properties of the rows are updated by separate subscriptions.
    private IObservable<bool> CanSave()
        => this.WhenAnyValue(m => m.IsLoaded).CombineLatest(
            ChangedLevels(),
            (isLoaded, _) => isLoaded && ReadInput() is { } input && input.FindProblem() is null);

    // Emits the list whenever it or one of its values changes.
    private IObservable<ImmutableList<OrderLevelViewModel>> ChangedLevels()
        => Observable.Switch(
            this.WhenAnyValue(m => m.Levels)
                .Select(levels => levels.Select(level => level.WhenAnyValue(l => l.MinNeed, l => l.Missing, (_, _) => Unit.Default))
                                        .Merge()
                                        .StartWith(Unit.Default)
                                        .Select(_ => levels)));

    private void ReviewInput(ImmutableList<OrderLevelViewModel> levels)
    {
        Message = null;
        foreach (OrderLevelViewModel level in levels)
        {
            level.IsDuplicate = !level.IsFixed
                             && level.MinNeed is not null
                             && levels.Any(other => other != level && other.MinNeed == level.MinNeed);
        }
    }

    private void DisposeCommands()
    {
        _ = AddCommand.DisposeWith(CompositeDisposable);
        _ = RemoveCommand.DisposeWith(CompositeDisposable);
        _ = EnterDefaultsCommand.DisposeWith(CompositeDisposable);
        _ = SaveCommand.DisposeWith(CompositeDisposable);
    }

    // Another browser may save at any time, which must not discard what is being typed here.
    private void Receive(OrderLevelSettings settings)
    {
        if(_loaded is not null && ReadInput() != _loaded || settings == _loaded)
        {
            return;
        }

        _loaded = settings;
        Show(settings);
        IsLoaded = true;
    }

    // Null while a field is empty.
    private OrderLevelSettings? ReadInput()
    {
        ImmutableList<OrderLevel?> levels = [.. Levels.Select(level => level.ToLevel())];
        return levels.Contains(null) ? null : new OrderLevelSettings(levels!);
    }

    private void Show(OrderLevelSettings settings)
    {
        ImmutableList<OrderLevelViewModel> previous = Levels;
        Levels = [.. settings.Levels.Select(level => new OrderLevelViewModel(level.MinNeed, level.Missing, level.MinNeed == 1, ErrorDispatcher))];
        foreach (OrderLevelViewModel level in previous)
        {
            level.Dispose();
        }
    }
}
