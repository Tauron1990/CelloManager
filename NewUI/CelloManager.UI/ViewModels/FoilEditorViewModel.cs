using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels;

public sealed partial class FoilEditorViewModel : ViewModelBase, IDisposable
{
    public FoilEditorViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager)
        : base(errorDispatcher)
        => throw new NotImplementedException();

    [ObservableAsProperty]
    public partial IReadOnlyList<FoilEditorGroup> Groups { get; }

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

    [ReactiveCommand]
    private void Select(ReadySpoolModel model) => throw new NotImplementedException();

    [ReactiveCommand]
    private void New() => throw new NotImplementedException();

    [ReactiveCommand]
    private void Cancel() => throw new NotImplementedException();

    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private Task Save() => throw new NotImplementedException();

    [ReactiveCommand(CanExecute = nameof(CanDelete))]
    private void RequestDelete() => throw new NotImplementedException();

    [ReactiveCommand]
    private void CancelDelete() => throw new NotImplementedException();

    [ReactiveCommand]
    private Task ConfirmDelete() => throw new NotImplementedException();

    private IObservable<bool> CanSave() => throw new NotImplementedException();

    private IObservable<bool> CanDelete() => throw new NotImplementedException();
}
