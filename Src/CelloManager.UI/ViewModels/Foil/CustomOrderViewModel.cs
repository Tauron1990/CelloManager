using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Flare.Abstractions;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>The content of one custom order dialog. Every opening of the dialog creates a new one.</summary>
public sealed partial class CustomOrderViewModel : ViewModelBase
{
    private readonly IOrderManager _orderManager;
    private readonly Func<CustomOrderViewModel, Task> _place;
    private readonly ISnackbarService _snackbarService;
    private HashSet<EntityId> _knownFoils = [];

    public CustomOrderViewModel(
        ErrorDispatcher errorDispatcher,
        ISpoolManager spoolManager,
        IOrderManager orderManager,
        ISnackbarService snackbarService,
        bool openMail,
        Func<CustomOrderViewModel, Task> place)
        : base(errorDispatcher)
    {
        _orderManager = orderManager;
        _snackbarService = snackbarService;
        _place = place;
        OpenMail = openMail;

        spoolManager.CurrentSpools
                    .ObserveOnUserInterface()
                    .ToCollection()
                    .Subscribe(UpdateFoils)
                    .DisposeWith(CompositeDisposable);
        ExplainInput();
        SummarizePositions();
        DisposeCommands();
    }

    [Reactive]
    public partial IReadOnlyList<FoilOption> Foils { get; private set; } = [];

    [Reactive]
    public partial FoilOption? SelectedFoil { get; set; }

    [Reactive]
    public partial string? Name { get; set; }

    [Reactive]
    public partial string? Category { get; set; }

    [Reactive]
    public partial int? Amount { get; set; }

    [Reactive]
    public partial bool OpenMail { get; set; }

    [Reactive]
    public partial bool IsNewFoil { get; private set; }

    [Reactive]
    public partial bool IsAdopting { get; private set; }

    [Reactive]
    public partial string? Message { get; private set; }

    /// <summary>Changes whenever the input is cleared. A control with an own state, like a search text, uses it as key to start again.</summary>
    [Reactive]
    public partial int InputNumber { get; private set; }

    [Reactive]
    public partial ImmutableList<CustomOrderPositionViewModel> Positions { get; private set; } = [];

    [ObservableAsProperty]
    public partial string? NameError { get; }

    [ObservableAsProperty]
    public partial string? CategoryError { get; }

    [ObservableAsProperty]
    public partial string? AmountError { get; }

    [ObservableAsProperty]
    public partial bool IsListValid { get; }

    [ObservableAsProperty]
    public partial string Total { get; }

    [ObservableAsProperty]
    public partial bool HasPendingInput { get; }

    public ImmutableList<OrderPosition> ToPositions() => [.. Positions.Select(position => position.ToPosition())];

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if(!disposing)
        {
            return;
        }

        foreach (CustomOrderPositionViewModel position in Positions)
        {
            position.Dispose();
        }
    }

    [ReactiveCommand]
    private void SwitchInput()
    {
        IsNewFoil = !IsNewFoil;
        SelectedFoil = null;
        Name = null;
        Category = null;
        Message = null;
    }

    [ReactiveCommand(CanExecute = nameof(CanAdd))]
    private void Add()
    {
        if(GetInputFoil(SelectedFoil, Name, Category) is not { } foil || Amount is not { } amount)
        {
            return;
        }

        EntityId id = SpoolData.CreateId(foil.Name, foil.Category);
        if(Positions.Find(position => position.SpoolId == id) is not { } listed)
        {
            Positions = Positions.Add(CreatePosition(foil, amount));
        }
        else if(!TryIncrease(listed, amount))
        {
            return;
        }

        ClearInput();
    }

    [ReactiveCommand]
    private void ClearInput()
    {
        SelectedFoil = null;
        Name = null;
        Category = null;
        Amount = null;
        Message = null;
        InputNumber++;
    }

    [ReactiveCommand]
    private void Remove(CustomOrderPositionViewModel position)
    {
        Message = null;
        Positions = Positions.Remove(position);
        position.Dispose();
    }

    [ReactiveCommand(CanExecute = nameof(CanAdopt))]
    private async Task AdoptMissing()
    {
        IsAdopting = true;
        // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
        try
        {
            ImmutableList<OrderPosition> missing = await _orderManager.GetMissingPositions().ConfigureAwait(true);
            if(missing.IsEmpty)
            {
                _snackbarService.Show("Es gibt nichts zu bestellen.", SnackbarSeverity.Info);
                return;
            }

            AppendUnlisted(missing);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
        finally
        {
            IsAdopting = false;
        }
    }

    [ReactiveCommand(CanExecute = nameof(CanPlace))]
    private Task Place() => _place(this);

    private IObservable<bool> CanAdd()
        => this.WhenAnyValue(
            m => m.SelectedFoil,
            m => m.Name,
            m => m.Category,
            m => m.Amount,
            (foil, name, category, amount) => GetInputFoil(foil, name, category) is not null
                                           && amount is not null
                                           && CustomOrderPositionViewModel.GetAmountError(amount) is null);

    private IObservable<bool> CanAdopt() => _orderManager.CanOrder.ObserveOnUserInterface().StartWith(false);

    // Uses the sources, because the properties are updated by separate subscriptions.
    private IObservable<bool> CanPlace()
        => ListIsValid().CombineLatest(
            InputIsPending(),
            this.WhenAnyValue(m => m.IsAdopting),
            (isValid, isPending, isAdopting) => isValid && !isPending && !isAdopting);

    private IObservable<bool> ListIsValid()
        => ChangedPositions().Select(positions => !positions.IsEmpty && positions.All(position => position.IsValid));

    private IObservable<bool> InputIsPending()
        => this.WhenAnyValue(
            m => m.SelectedFoil,
            m => m.Name,
            m => m.Category,
            m => m.Amount,
            (foil, name, category, amount) => foil is not null || amount is not null || !string.IsNullOrEmpty(name) || !string.IsNullOrEmpty(category));

    // Emits the list whenever it or one of its amounts changes.
    private IObservable<ImmutableList<CustomOrderPositionViewModel>> ChangedPositions()
        => Observable.Switch(
            this.WhenAnyValue(m => m.Positions)
                .Select(positions => positions.Select(position => position.WhenAnyValue(p => p.Amount).Select(_ => Unit.Default))
                                              .Merge()
                                              .StartWith(Unit.Default)
                                              .Select(_ => positions)));

    private void ExplainInput()
    {
        _nameErrorHelper = this.WhenAnyValue(m => m.Name)
                               .Select(FoilInput.GetNameError)
                               .ToProperty(this, t => t.NameError)
                               .DisposeWith(CompositeDisposable);
        _categoryErrorHelper = this.WhenAnyValue(m => m.Category)
                                   .Select(FoilInput.GetCategoryError)
                                   .ToProperty(this, t => t.CategoryError)
                                   .DisposeWith(CompositeDisposable);
        _amountErrorHelper = this.WhenAnyValue(m => m.Amount)
                                 .Select(CustomOrderPositionViewModel.GetAmountError)
                                 .ToProperty(this, t => t.AmountError)
                                 .DisposeWith(CompositeDisposable);
        _hasPendingInputHelper = InputIsPending()
                                .ToProperty(this, t => t.HasPendingInput)
                                .DisposeWith(CompositeDisposable);
    }

    private void SummarizePositions()
    {
        _isListValidHelper = ListIsValid()
                            .ToProperty(this, t => t.IsListValid)
                            .DisposeWith(CompositeDisposable);
        _totalHelper = ChangedPositions()
                      .Select(GetTotal)
                      .ToProperty(this, t => t.Total, string.Empty)
                      .DisposeWith(CompositeDisposable);
    }

    private void DisposeCommands()
    {
        _ = SwitchInputCommand.DisposeWith(CompositeDisposable);
        _ = AddCommand.DisposeWith(CompositeDisposable);
        _ = ClearInputCommand.DisposeWith(CompositeDisposable);
        _ = RemoveCommand.DisposeWith(CompositeDisposable);
        _ = AdoptMissingCommand.DisposeWith(CompositeDisposable);
        _ = PlaceCommand.DisposeWith(CompositeDisposable);
    }

    private void UpdateFoils(IReadOnlyCollection<ReadySpoolModel> spools)
    {
        _knownFoils = [.. spools.Select(spool => spool.Data.Id)];
        Foils =
        [
            .. spools.OrderBy(spool => spool.Category, ReadySpoolSorter.CategorySorter)
                     .ThenBy(spool => spool.Name, ReadySpoolSorter.NameSorter)
                     .Select(spool => new FoilOption(spool.Name, spool.Category)),
        ];

        foreach (CustomOrderPositionViewModel position in Positions)
        {
            position.IsNew = !_knownFoils.Contains(position.SpoolId);
        }
    }

    private CustomOrderPositionViewModel CreatePosition(FoilOption foil, int amount)
        => new(foil, amount, !_knownFoils.Contains(SpoolData.CreateId(foil.Name, foil.Category)), ErrorDispatcher);

    private bool TryIncrease(CustomOrderPositionViewModel listed, int amount)
    {
        if(!listed.IsValid)
        {
            Message = $"Die Menge von „{listed.Label}“ in der Liste ist ungültig. Bitte zuerst korrigieren.";
            return false;
        }

        int sum = listed.Amount.GetValueOrDefault() + amount;
        if(sum > OrderPosition.MaxAmount)
        {
            Message = $"Zusammen wären es mehr als {OrderPosition.MaxAmount} Rollen. Es wurde nichts geändert.";
            return false;
        }

        listed.Amount = sum;
        return true;
    }

    private void AppendUnlisted(ImmutableList<OrderPosition> missing)
    {
        HashSet<EntityId> listed = [.. Positions.Select(position => position.SpoolId)];
        Positions = Positions.AddRange(
            missing.Where(position => !listed.Contains(SpoolData.CreateId(position.Name, position.Category)))
                   .OrderBy(position => position.Category, ReadySpoolSorter.CategorySorter)
                   .ThenBy(position => position.Name, ReadySpoolSorter.NameSorter)
                   .Select(position => CreatePosition(new FoilOption(position.Name, position.Category), position.Amount.Value)));
    }

    private static FoilOption? GetInputFoil(FoilOption? selected, string? name, string? category)
    {
        if(selected is not null)
        {
            return selected;
        }

        return SpoolName.TryFrom(name ?? string.Empty, out SpoolName? spoolName)
            && SpoolCategory.TryFrom(category ?? string.Empty, out SpoolCategory? spoolCategory)
                ? new FoilOption(spoolName, spoolCategory)
                : null;
    }

    private static string GetTotal(ImmutableList<CustomOrderPositionViewModel> positions)
    {
        long total = positions.Sum(position => position.IsValid ? (long)position.Amount.GetValueOrDefault() : 0);

        return total == 1 ? "Gesamt: 1 Rolle" : $"Gesamt: {total} Rollen";
    }
}
