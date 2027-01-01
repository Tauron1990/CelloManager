using System.Collections.Immutable;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Microsoft.AspNetCore.Components;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>Books the counted amounts of all foils together.</summary>
public sealed partial class StockCorrectionViewModel : ViewModelBase
{
    private readonly NavigationManager _navigation;
    private readonly ISpoolManager _spoolManager;
    private Dictionary<EntityId, StockCorrectionRowViewModel> _rows = [];

    public StockCorrectionViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager, NavigationManager navigation)
        : base(errorDispatcher)
    {
        _spoolManager = spoolManager;
        _navigation = navigation;
        DisposeCommands();
        spoolManager.CurrentSpools.ObserveOnUserInterface().ToCollection().Subscribe(Receive).DisposeWith(CompositeDisposable);
    }

    [Reactive]
    public partial IReadOnlyList<StockCorrectionCategory> Categories { get; private set; } = [];

    [Reactive]
    public partial string? SelectedCategory { get; set; }

    [Reactive]
    public partial string Summary { get; private set; } = "0 gezählt, 0 Abweichungen";

    [Reactive]
    public partial string? Message { get; private set; }

    [Reactive]
    public partial string? Problem { get; private set; }

    [Reactive]
    public partial bool IsLeaveDialogOpen { get; set; }

    [Reactive]
    public partial bool IsBooking { get; private set; }

    [Reactive]
    public partial bool IsBookable { get; private set; }

    /// <summary>Starts with empty fields, because the view model outlives the page.</summary>
    public void Start()
    {
        IsLeaveDialogOpen = false;
        ClearFields();
        Message = null;
        Problem = null;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if(!disposing)
        {
            return;
        }

        foreach (StockCorrectionRowViewModel row in _rows.Values)
        {
            row.Dispose();
        }
    }

    [ReactiveCommand(CanExecute = nameof(CanBook))]
    private async Task Book()
    {
        IsBooking = true;
        Message = null;
        Problem = null;
        // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
        try
        {
            ImmutableList<StockCorrection> corrections = [.. _rows.Values.Where(row => row.Difference is not null and not 0).Select(row => row.ToCorrection())];
            if(!await _spoolManager.CorrectStock(corrections).ConfigureAwait(true))
            {
                Problem = "Es wurde nichts gebucht, weil es eine der gezählten Folien nicht mehr gibt.";
                return;
            }

            ClearFields();
            Message = corrections.Count == 1 ? "1 Korrektur wurde gebucht." : $"{corrections.Count} Korrekturen wurden gebucht.";
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
        finally
        {
            IsBooking = false;
        }
    }

    [ReactiveCommand]
    private void GoBack()
    {
        if(_rows.Values.Any(row => row.Counted is not null))
        {
            IsLeaveDialogOpen = true;
            return;
        }

        Leave();
    }

    [ReactiveCommand]
    private void Stay() => IsLeaveDialogOpen = false;

    [ReactiveCommand]
    private void Discard()
    {
        IsLeaveDialogOpen = false;
        ClearFields();
        Leave();
    }

    private IObservable<bool> CanBook() => this.WhenAnyValue(m => m.IsBookable);

    private void Leave() => _navigation.NavigateTo("cellomanager");

    private void DisposeCommands()
    {
        _ = BookCommand.DisposeWith(CompositeDisposable);
        _ = GoBackCommand.DisposeWith(CompositeDisposable);
        _ = StayCommand.DisposeWith(CompositeDisposable);
        _ = DiscardCommand.DisposeWith(CompositeDisposable);
    }

    private void ClearFields()
    {
        foreach (StockCorrectionRowViewModel row in _rows.Values)
        {
            row.Counted = null;
        }
    }

    private void ChangeInput()
    {
        Message = null;
        Problem = null;
        ReviewInput();
    }

    private void ReviewInput()
    {
        int[] differences = [.. _rows.Values.Where(row => row.Difference is not null).Select(row => row.Difference.GetValueOrDefault())];
        int deviations = differences.Count(difference => difference != 0);
        Summary = $"{differences.Length} gezählt, {deviations} {(deviations == 1 ? "Abweichung" : "Abweichungen")}";
        IsBookable = deviations > 0 && _rows.Values.All(row => row.Error is null);
    }

    private void Receive(IReadOnlyCollection<ReadySpoolModel> models)
    {
        // The list is also empty for a moment while a lost connection is restored. The input must survive that.
        if(models.Count == 0)
        {
            Categories = [];
            ReviewInput();
            return;
        }

        Dictionary<EntityId, StockCorrectionRowViewModel> previous = _rows;
        _rows = models.ToDictionary(model => model.Data.Id, model => GetRow(previous, model));
        Categories = GroupByCategory(_rows.Values);
        foreach ((EntityId _, StockCorrectionRowViewModel removed) in previous.Where(row => !_rows.ContainsKey(row.Key)))
        {
            removed.Dispose();
        }

        ReviewInput();
    }

    private StockCorrectionRowViewModel GetRow(Dictionary<EntityId, StockCorrectionRowViewModel> previous, ReadySpoolModel model)
    {
        if(!previous.TryGetValue(model.Data.Id, out StockCorrectionRowViewModel? row))
        {
            return new StockCorrectionRowViewModel(model, ChangeInput, ErrorDispatcher);
        }

        row.Update(model);
        return row;
    }

    private static IReadOnlyList<StockCorrectionCategory> GroupByCategory(IEnumerable<StockCorrectionRowViewModel> rows)
        =>
        [
            .. rows
              .GroupBy(row => row.Model.Category)
              .OrderBy(group => group.Key, ReadySpoolSorter.CategorySorter)
              .Select(group => new StockCorrectionCategory(group.Key.Value, [.. group.OrderBy(row => row.Model, ReadySpoolSorter.ModelSorter)])),
        ];
}
