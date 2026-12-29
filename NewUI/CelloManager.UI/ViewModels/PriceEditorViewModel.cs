using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels;

public sealed partial class PriceEditorViewModel : ViewModelBase, IDisposable
{
    public PriceEditorViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager, ISpoolPriceManager spoolPriceManager)
        : base(errorDispatcher)
        => throw new NotImplementedException();

    [ObservableAsProperty]
    public partial IReadOnlyList<string> Categories { get; }

    [ObservableAsProperty]
    public partial string? PriceError { get; }

    [ObservableAsProperty]
    public partial string? LenghtError { get; }

    [Reactive]
    public partial string? SelectedCategory { get; set; }

    [Reactive]
    public partial double? Price { get; set; }

    [Reactive]
    public partial double? Lenght { get; set; }

    [Reactive]
    public partial bool IsLoading { get; private set; }

    [Reactive]
    public partial string? Message { get; private set; }

    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private Task Save() => throw new NotImplementedException();

    private IObservable<bool> CanSave() => throw new NotImplementedException();
}
