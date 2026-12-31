using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

public sealed partial class CustomOrderPositionViewModel : ViewModelBase
{
    private readonly FoilOption _foil;

    public CustomOrderPositionViewModel(FoilOption foil, int amount, bool isNew, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
    {
        _foil = foil;
        SpoolId = SpoolData.CreateId(foil.Name, foil.Category);
        Amount = amount;
        IsNew = isNew;

        _amountErrorHelper = this.WhenAnyValue(m => m.Amount)
                                 .Select(value => value is null ? "Bitte die Menge eingeben." : GetAmountError(value))
                                 .ToProperty(this, t => t.AmountError)
                                 .DisposeWith(CompositeDisposable);
        _titleHelper = this.WhenAnyValue(m => m.IsNew)
                           .Select(unknown => unknown ? $"{Label} (neu)" : Label)
                           .ToProperty(this, t => t.Title, string.Empty)
                           .DisposeWith(CompositeDisposable);
    }

    public EntityId SpoolId { get; }

    public string Label => _foil.Label;

    [Reactive]
    public partial int? Amount { get; set; }

    [Reactive]
    public partial bool IsNew { get; set; }

    [ObservableAsProperty]
    public partial string? AmountError { get; }

    [ObservableAsProperty]
    public partial string Title { get; }

    // Calculated from Amount, because the helpers are updated by separate subscriptions.
    public bool IsValid => Amount is not null && GetAmountError(Amount) is null;

    public OrderPosition ToPosition() => new(_foil.Name, _foil.Category, SpoolAmount.From(Amount ?? 0));

    public static string? GetAmountError(int? amount)
        => amount is null or >= 1 and <= OrderPosition.MaxAmount
            ? null
            : $"Der Wert muss zwischen 1 und {OrderPosition.MaxAmount} liegen.";
}
