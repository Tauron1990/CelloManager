using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

public sealed partial class FoilViewModel : ViewModelBase
{
    public FoilViewModel(ReadySpoolModel model, IObservableCache<StockHistoryFoil, EntityId> history, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
    {
        Model = model;
        history.Watch(model.Data.Id)
               .Subscribe(change => HasConsumption = change.Reason != ChangeReason.Remove && change.Current.Consumption > 0)
               .DisposeWith(CompositeDisposable);

        _ = IncrementCommand.DisposeWith(CompositeDisposable);
        _ = DecrementCommand.DisposeWith(CompositeDisposable);
        _ = ReturnCommand.DisposeWith(CompositeDisposable);
    }

    public ReadySpoolModel Model
    {
        get;
        private set
        {
            field = value;
            Amount = value.Amount;
            NeedAmountText = value.NeedAmountSet ? value.NeedAmount.Value.ToString(CultureInfo.CurrentCulture) : "–";
        }
    }

    public string Name => Model.Name.Value;

    [Reactive]
    public partial SpoolAmount Amount { get; private set; }

    [Reactive]
    public partial string NeedAmountText { get; private set; } = string.Empty;

    [Reactive]
    public partial bool HasConsumption { get; private set; }

    public void Update(ReadySpoolModel model) => Model = model;

    [ReactiveCommand(CanExecute = nameof(CanIncrement))]
    private Task Increment() => Book(() => Model.RunIncrement());

    [ReactiveCommand(CanExecute = nameof(CanDecrement))]
    private Task Decrement() => Book(() => Model.RunDecrement());

    [ReactiveCommand(CanExecute = nameof(CanReturn))]
    private Task Return() => Book(() => Model.RunReturn());

    private IObservable<bool> CanReturn()
        => this.WhenAnyValue(m => m.Amount, m => m.HasConsumption, (amount, hasConsumption) => amount.CanIncrement && hasConsumption)
               .CombineLatest(
                    IncrementCommand.IsExecuting.StartWith(false),
                    DecrementCommand.IsExecuting.StartWith(false),
                    (isPossible, isAdding, isRemoving) => isPossible && !isAdding && !isRemoving);

    private IObservable<bool> CanIncrement() => this.WhenAnyValue(m => m.Amount).Select(amount => amount.CanIncrement);

    private IObservable<bool> CanDecrement() => this.WhenAnyValue(m => m.Amount).Select(amount => amount.CanDecrement);

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task Book(Func<IObservable<Unit>> booking)
    {
        try
        {
            await booking();
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }
}