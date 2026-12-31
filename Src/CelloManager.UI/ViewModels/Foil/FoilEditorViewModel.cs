using System.Collections.Immutable;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

public sealed partial class FoilEditorViewModel : ViewModelBase
{
    private const int AmountLimit = short.MaxValue;
    private const string DuplicateMessage = "Eine Folie mit diesem Namen und dieser Kategorie existiert bereits.";
    private const string DeletedMessage = "Die Folie wurde inzwischen gelöscht.";
    private const string RejectedMessage = "Die Änderung wurde nicht übernommen.";

    private readonly ISpoolManager _spoolManager;

    // Changes whenever a form is opened or closed, so that a late answer does not affect another form.
    private int _formVersion;

    // The foil as it was when it was selected. The server books the difference to it, so live changes must not replace it.
    private SpoolData? _original;

    public FoilEditorViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager)
        : base(errorDispatcher)
    {
        _spoolManager = spoolManager;

        _groupsHelper = spoolManager
                       .CurrentSpools
                       .ObserveOnUserInterface()
                       .ToCollection()
                       .Select(GroupByCategory)
                       .ToProperty(this, t => t.Groups, [])
                       .DisposeWith(CompositeDisposable);
        _nameErrorHelper = this.WhenAnyValue(m => m.Name)
                               .Select(GetNameError)
                               .ToProperty(this, t => t.NameError)
                               .DisposeWith(CompositeDisposable);
        _categoryErrorHelper = this.WhenAnyValue(m => m.Category)
                                   .Select(GetCategoryError)
                                   .ToProperty(this, t => t.CategoryError)
                                   .DisposeWith(CompositeDisposable);
        _amountErrorHelper = this.WhenAnyValue(m => m.Amount)
                                 .Select(GetAmountError)
                                 .ToProperty(this, t => t.AmountError)
                                 .DisposeWith(CompositeDisposable);
        _needAmountErrorHelper = this.WhenAnyValue(m => m.NeedAmount)
                                     .Select(GetAmountError)
                                     .ToProperty(this, t => t.NeedAmountError)
                                     .DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial IReadOnlyList<FoilEditorGroup> Groups { get; }

    /// <summary>Names of the categories whose panels are open; all others are collapsed.</summary>
    [Reactive]
    public partial ImmutableHashSet<string> ExpandedCategories { get; private set; } = [];

    [ObservableAsProperty]
    public partial string? NameError { get; }

    [ObservableAsProperty]
    public partial string? CategoryError { get; }

    [ObservableAsProperty]
    public partial string? AmountError { get; }

    [ObservableAsProperty]
    public partial string? NeedAmountError { get; }

    [Reactive]
    public partial string? Name { get; set; }

    [Reactive]
    public partial string? Category { get; set; }

    [Reactive]
    public partial int? Amount { get; set; }

    [Reactive]
    public partial int? NeedAmount { get; set; }

    [Reactive]
    public partial bool IsEditing { get; private set; }

    [Reactive]
    public partial bool IsNew { get; private set; }

    [Reactive]
    public partial EntityId? SelectedId { get; private set; }

    [Reactive]
    public partial bool IsDeleteDialogOpen { get; set; }

    [Reactive]
    public partial string? Message { get; private set; }

    /// <summary>Names the stored foil, not the possibly changed input.</summary>
    public string DeleteQuestion => _original is null ? string.Empty : $"„{_original.Name.Value}“ aus „{_original.Category.Value}“ wird endgültig gelöscht.";

    public void SetExpanded(string category, bool isExpanded)
        => ExpandedCategories = isExpanded ? ExpandedCategories.Add(category) : ExpandedCategories.Remove(category);

    [ReactiveCommand]
    private void Select(ReadySpoolModel model)
    {
        OpenForm(model.Data);
        Name = model.Name.Value;
        Category = model.Category.Value;
        Amount = model.Amount.Value;
        NeedAmount = model.NeedAmountSet ? model.NeedAmount.Value : null;
    }

    [ReactiveCommand]
    private void New()
    {
        OpenForm(null);
        Name = null;
        Category = null;
        Amount = 0;
        NeedAmount = null;
    }

    [ReactiveCommand]
    private void Cancel() => CloseForm();

    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private Task Save()
    {
        if(!SpoolName.TryFrom(Name ?? string.Empty, out SpoolName? name)
        || !SpoolCategory.TryFrom(Category ?? string.Empty, out SpoolCategory? category)
        || Amount is not { } amount)
        {
            return Task.CompletedTask;
        }

        SpoolAmount needAmount = NeedAmount is > 0 and var needed ? SpoolAmount.From(needed) : SpoolAmount.NotSet;
        SpoolData input = SpoolData.New(name, category, amount, needAmount);
        SpoolData? original = _original;
        return Submit(() => original is null ? Create(input) : Update(original, input));
    }

    [ReactiveCommand(CanExecute = nameof(CanDelete))]
    private void RequestDelete() => IsDeleteDialogOpen = true;

    [ReactiveCommand]
    private void CancelDelete() => IsDeleteDialogOpen = false;

    [ReactiveCommand]
    private Task ConfirmDelete()
    {
        IsDeleteDialogOpen = false;
        return _original is { } original
            ? Submit(async () => await _spoolManager.Delete(original.Id).ConfigureAwait(true) ? null : RejectedMessage)
            : Task.CompletedTask;
    }

    private IObservable<bool> CanSave()
        => this.WhenAnyValue(m => m.IsEditing).CombineLatest(this.WhenAnyValue(m => m.Name).Select(name => !string.IsNullOrEmpty(name) && GetNameError(name) is null),
            this.WhenAnyValue(m => m.Category).Select(category => !string.IsNullOrEmpty(category) && GetCategoryError(category) is null),
            this.WhenAnyValue(m => m.Amount).Select(amount => amount is not null && GetAmountError(amount) is null),
            this.WhenAnyValue(m => m.NeedAmount).Select(needAmount => GetAmountError(needAmount) is null),
            (isEditing, name, category, amount, needAmount) => isEditing && name && category && amount && needAmount);

    private IObservable<bool> CanDelete() => this.WhenAnyValue(m => m.SelectedId).Select(id => id is not null);

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task Submit(Func<Task<string?>> request)
    {
        int version = _formVersion;
        Message = null;
        try
        {
            string? problem = await request().ConfigureAwait(true);
            if(version != _formVersion)
            {
                return;
            }

            if(problem is null)
            {
                CloseForm();
            }
            else
            {
                Message = problem;
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private async Task<string?> Create(SpoolData input)
    {
        if(!await _spoolManager.ValidateName(new ValidateNameRequest(input.Name.Value, input.Category.Value)).ConfigureAwait(true))
        {
            return DuplicateMessage;
        }

        bool created = await _spoolManager.CreateSpool(input.Name, input.Category, input.Amount, input.NeedAmount).ConfigureAwait(true);
        if(!created)
        {
            return RejectedMessage;
        }

        // Shows the new foil, also if its category is collapsed.
        SetExpanded(input.Category.Value, true);
        return null;
    }

    private async Task<string?> Update(SpoolData original, SpoolData input)
    {
        // The server would create a deleted foil again.
        if(!await _spoolManager.Exist(original.Name, original.Category).ConfigureAwait(true))
        {
            return DeletedMessage;
        }

        if(!await _spoolManager.ValidateModifyName(new OldValidateNameRequest(original, input.Name, input.Category)).ConfigureAwait(true))
        {
            return DuplicateMessage;
        }

        bool updated = await _spoolManager.UpdateSpool(original, input.Name, input.Category, input.Amount, input.NeedAmount).ConfigureAwait(true);
        return updated ? null : RejectedMessage;
    }

    private void OpenForm(SpoolData? original)
    {
        ResetForm(original);
        IsNew = original is null;
        IsEditing = true;
    }

    private void CloseForm()
    {
        ResetForm(null);
        IsNew = false;
        IsEditing = false;
    }

    private void ResetForm(SpoolData? original)
    {
        _formVersion++;
        _original = original;
        SelectedId = original?.Id;
        IsDeleteDialogOpen = false;
        Message = null;
    }

    private static string? GetNameError(string? name)
        => string.IsNullOrEmpty(name) || SpoolName.TryFrom(name, out _) ? null : "Der Name muss mit einer Zahl beginnen.";

    private static string? GetCategoryError(string? category)
        => string.IsNullOrEmpty(category) || SpoolCategory.TryFrom(category, out _) ? null : "Die Kategorie muss Buchstaben oder Ziffern enthalten.";

    private static string? GetAmountError(int? amount)
        => amount is null or >= 0 and < AmountLimit ? null : $"Der Wert muss zwischen 0 und {AmountLimit - 1} liegen.";

    private static IReadOnlyList<FoilEditorGroup> GroupByCategory(IReadOnlyCollection<ReadySpoolModel> foils)
        =>
        [
            .. foils
              .GroupBy(foil => foil.Category)
              .OrderBy(group => group.Key, ReadySpoolSorter.CategorySorter)
              .Select(group => new FoilEditorGroup(group.Key.Value, [.. group.OrderBy(foil => foil, ReadySpoolSorter.ModelSorter)])),
        ];
}