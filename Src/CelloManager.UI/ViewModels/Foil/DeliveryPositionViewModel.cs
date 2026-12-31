using System.Globalization;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

public sealed partial class DeliveryPositionViewModel : ViewModelBase
{
    private const int AmountLimit = short.MaxValue;

    public DeliveryPositionViewModel(OrderedSpool spool, int ordered, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
    {
        SpoolId = spool.SpoolId;
        Label = $"{spool.Category.Value} {spool.Name.Value}";
        Ordered = ordered;
        Delivered = ordered;

        _amountErrorHelper = this.WhenAnyValue(m => m.Delivered)
                                 .Select(GetAmountError)
                                 .ToProperty(this, t => t.AmountError)
                                 .DisposeWith(CompositeDisposable);
        _comparisonHelper = this.WhenAnyValue(m => m.Delivered)
                                .Select(GetComparison)
                                .ToProperty(this, t => t.Comparison, string.Empty)
                                .DisposeWith(CompositeDisposable);
    }

    public EntityId SpoolId { get; }

    public string Label { get; }

    public int Ordered { get; }

    [Reactive]
    public partial int? Delivered { get; set; }

    [ObservableAsProperty]
    public partial string? AmountError { get; }

    [ObservableAsProperty]
    public partial string Comparison { get; }

    // Calculated from Delivered, because the helpers are updated by separate subscriptions.
    public bool IsValid => GetAmountError(Delivered) is null;

    public bool IsDeviating => IsValid && Delivered != Ordered;

    private static string? GetAmountError(int? amount)
        => amount switch
        {
            null => "Bitte die gelieferte Menge eingeben.",
            >= 0 and < AmountLimit => null,
            _ => $"Der Wert muss zwischen 0 und {AmountLimit - 1} liegen.",
        };

    private string GetComparison(int? delivered)
        => delivered is { } amount && amount != Ordered
            ? $"Bestellt: {Ordered}, Abweichung: {(amount - Ordered).ToString("+0;-0", CultureInfo.CurrentCulture)}"
            : $"Bestellt: {Ordered}";
}
