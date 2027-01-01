using System.Globalization;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>The counted amount of one foil.</summary>
public sealed partial class StockCorrectionRowViewModel : ViewModelBase
{
    private readonly Action _inputChanged;

    // The stock that was shown when the amount was entered. Later bookings must not change the booked difference.
    private int _shown;

    public StockCorrectionRowViewModel(ReadySpoolModel model, Action inputChanged, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
    {
        _inputChanged = inputChanged;
        Model = model;
        Stock = model.Amount.Value;
    }

    public ReadySpoolModel Model { get; private set; }

    public string Label => $"{Model.Category.Value} {Model.Name.Value}";

    [Reactive]
    public partial int Stock { get; private set; }

    [Reactive]
    public partial string? Error { get; private set; }

    [Reactive]
    public partial string? Result { get; private set; }

    /// <summary>The input; null means not counted.</summary>
    public int? Counted
    {
        get;
        set
        {
            if(field == value)
            {
                return;
            }

            _shown = Stock;
            this.RaiseAndSetIfChanged(ref field, value);
            Review();
            _inputChanged();
        }
    }

    /// <summary>The valid difference to the stock; null if nothing valid was entered.</summary>
    public int? Difference => Counted is { } counted and >= 0 and <= StockCorrection.MaxAmount ? counted - _shown : null;

    public void Update(ReadySpoolModel model)
    {
        Model = model;
        Stock = model.Amount.Value;
        Review();
    }

    public StockCorrection ToCorrection() => new(Model.Data.Id, Counted.GetValueOrDefault(), _shown);

    private void Review()
    {
        Error = Counted is not null && Difference is null ? $"Der Wert muss zwischen 0 und {StockCorrection.MaxAmount} liegen." : null;
        Result = Difference is { } difference ? Describe(difference) : null;
    }

    private string Describe(int difference)
    {
        string text = difference == 0 ? "stimmt" : difference.ToString("+0;\u22120", CultureInfo.InvariantCulture);
        return Stock == _shown ? text : $"{text}, danach {StockCorrection.Apply(Stock, _shown + difference, _shown)}";
    }
}
