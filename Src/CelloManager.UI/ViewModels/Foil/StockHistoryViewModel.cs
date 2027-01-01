using System.Collections.Immutable;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>The recorded movements, page by page and filtered.</summary>
public sealed partial class StockHistoryViewModel : ViewModelBase
{
    private readonly IStockHistoryManager _stockHistoryManager;
    private readonly IBrowserTimeZone _timeZone;

    // All requests run one after the other; whatever arrives in the meantime is only noted.
    private bool _isLoading;
    private bool _needsRefresh;
    private bool _wantsOlder;

    // The number of the oldest shown movement; null shows the newest page.
    private long? _oldest;

    public StockHistoryViewModel(ErrorDispatcher errorDispatcher, IStockHistoryManager stockHistoryManager, IBrowserTimeZone timeZone)
        : base(errorDispatcher)
    {
        _stockHistoryManager = stockHistoryManager;
        _timeZone = timeZone;
        _ = ShowOlderCommand.DisposeWith(CompositeDisposable);
    }

    public static IReadOnlyList<StockMovementGroup?> Groups { get; } = [.. Enum.GetValues<StockMovementGroup>().Cast<StockMovementGroup?>()];

    [Reactive]
    public partial IReadOnlyList<StockHistoryFoilOption> Foils { get; private set; } = [];

    [Reactive]
    public partial StockHistoryFoilOption? SelectedFoil { get; set; }

    [Reactive]
    public partial StockMovementGroup? SelectedGroup { get; set; }

    [Reactive]
    public partial ImmutableList<StockMovementModel> Movements { get; private set; } = [];

    [Reactive]
    public partial bool HasOlder { get; private set; }

    [Reactive]
    public partial bool IsLoaded { get; private set; }

    public static string GetName(StockMovementGroup? group)
        => group switch
        {
            StockMovementGroup.Consumption => "Verbrauch",
            StockMovementGroup.Receipts => "Zugänge",
            StockMovementGroup.Corrections => "Korrekturen",
            _ => "Alle Bewegungen",
        };

    /// <summary>Starts without filters and follows new movements until the result is disposed.</summary>
    public IDisposable Open()
    {
        SelectedFoil = null;
        SelectedGroup = null;
        CompositeDisposable subscriptions = new();
        this.WhenAnyValue(m => m.SelectedFoil, m => m.SelectedGroup, (foil, group) => (foil?.Id, group))
            .DistinctUntilChanged()
            .Subscribe(_ => ChangeFilter())
            .DisposeWith(subscriptions);
        _stockHistoryManager.Foils.ObserveOnUserInterface().ToCollection().Subscribe(Receive).DisposeWith(subscriptions);
        return subscriptions;
    }

    [ReactiveCommand(CanExecute = nameof(CanShowOlder))]
    private Task ShowOlder()
    {
        _wantsOlder = true;
        return Load();
    }

    private IObservable<bool> CanShowOlder() => this.WhenAnyValue(m => m.HasOlder);

    private void ChangeFilter()
    {
        _oldest = null;
        _wantsOlder = false;
        Movements = [];
        HasOlder = false;
        IsLoaded = false;
        Refresh();
    }

    private void Receive(IReadOnlyCollection<StockHistoryFoil> foils)
    {
        Foils =
        [
            .. foils.OrderBy(foil => foil.Category, ReadySpoolSorter.CategorySorter)
                    .ThenBy(foil => foil.Name, ReadySpoolSorter.NameSorter)
                    .Select(CreateOption),
        ];

        // The list is also empty for a moment while a lost connection is restored. The filter must survive that.
        if(SelectedFoil is { } selected && Foils.Count > 0)
        {
            SelectedFoil = Foils.FirstOrDefault(foil => foil.Id == selected.Id);
        }

        Refresh();
    }

    private static StockHistoryFoilOption CreateOption(StockHistoryFoil foil)
    {
        string label = $"{foil.Category.Value} {foil.Name.Value}";
        return new StockHistoryFoilOption(foil.Id, foil.IsDeleted ? $"{label} (gelöscht)" : label);
    }

    private void Refresh()
    {
        _needsRefresh = true;
        _ = Load();
    }

    private async Task Load()
    {
        if(_isLoading)
        {
            return;
        }

        _isLoading = true;
        try
        {
            TimeZoneInfo timeZone = await _timeZone.Get().ConfigureAwait(true);
            while (_needsRefresh || _wantsOlder)
            {
                await LoadNext(timeZone).ConfigureAwait(true);
            }
        }
        catch (Exception error)
        {
            _wantsOlder = false;
            _needsRefresh = false;
            ErrorDispatcher.Send(error);
        }
        finally
        {
            _isLoading = false;
        }
    }

    // A refresh reads everything from the oldest shown movement on, so that no change of the shown rows is missed.
    private async Task LoadNext(TimeZoneInfo timeZone)
    {
        (EntityId? Foil, StockMovementGroup? Group) filter = (SelectedFoil?.Id, SelectedGroup);
        bool isRefresh = _needsRefresh || _oldest is null;
        StockMovementQuery query = new(filter.Foil, filter.Group, isRefresh ? null : _oldest, isRefresh ? _oldest : null);
        _wantsOlder = _wantsOlder && isRefresh && _oldest is not null;
        _needsRefresh = _needsRefresh && !isRefresh;

        StockMovementPage page = await _stockHistoryManager.GetMovements(query).ConfigureAwait(true);
        if(filter != (SelectedFoil?.Id, SelectedGroup))
        {
            return;
        }

        IEnumerable<StockMovementModel> rows = page.Movements.Select(movement => StockMovementModel.Create(movement, timeZone));
        Movements = isRefresh ? [.. rows] : [.. Movements, .. rows];
        _oldest = Movements.Count > 0 ? Movements[^1].Number : null;
        HasOlder = page.HasOlder;
        IsLoaded = true;
    }
}
