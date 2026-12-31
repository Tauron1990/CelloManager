using System.Globalization;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;

namespace CelloManager.UI.ViewModels.Foil;

public sealed partial class FoilTotalValueViewModel : ViewModelBase
{
    public FoilTotalValueViewModel(ErrorDispatcher errorDispatcher, ISpoolPriceManager spoolPriceManager)
        : base(errorDispatcher)
    {
        _totalTextHelper = spoolPriceManager
                          .CompledPrice
                          .ObserveOnUserInterface()
                          .Select(FormatTotal)
                          .ToProperty(this, t => t.TotalText, string.Empty)
                          .DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial string TotalText { get; }

    private static string FormatTotal(SpoolPrice total)
        => $"Gesamtwert: {total.Value.ToString("N2", CultureInfo.CurrentCulture)} €";
}