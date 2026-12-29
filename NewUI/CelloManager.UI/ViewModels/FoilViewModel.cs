using System.Globalization;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels;

public sealed partial class FoilViewModel : ViewModelBase
{
    public FoilViewModel(ReadySpoolModel model, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
    {
        Model = model;

        _ = IncrementCommand.DisposeWith(CompositeDisposable);
        _ = DecrementCommand.DisposeWith(CompositeDisposable);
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

    public void Update(ReadySpoolModel model) => Model = model;

    [ReactiveCommand(CanExecute = nameof(CanIncrement))]
    private Task Increment() => Book(() => Model.RunIncrement());

    [ReactiveCommand(CanExecute = nameof(CanDecrement))]
    private Task Decrement() => Book(() => Model.RunDecrement());

    private IObservable<bool> CanIncrement() => this.WhenAnyValue(m => m.Amount).Select(amount => amount.CanIncrement);

    private IObservable<bool> CanDecrement() => this.WhenAnyValue(m => m.Amount).Select(amount => amount.CanDecrement);

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task Book(Func<IObservable<System.Reactive.Unit>> booking)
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
