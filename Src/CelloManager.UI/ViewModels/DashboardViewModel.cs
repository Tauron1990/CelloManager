using System.Globalization;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using Microsoft.AspNetCore.Components;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels;

public sealed partial class DashboardViewModel : ViewModelBase
{
    private const string NoValueText = "–";

    private readonly NavigationManager _navigationManager;

    public DashboardViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager, ISpoolPriceManager spoolPriceManager, NavigationManager navigationManager)
        : base(errorDispatcher)
    {
        _navigationManager = navigationManager;

        _amountTextHelper = spoolManager
                           .Count
                           .ObserveOnUserInterface()
                           .Select(FormatAmount)
                           .DistinctUntilChanged()
                           .ToProperty(this, t => t.AmountText, NoValueText)
                           .DisposeWith(CompositeDisposable);

        _priceTextHelper = spoolPriceManager
                          .CompledPrice
                          .ObserveOnUserInterface()
                          .Select(FormatPrice)
                          .DistinctUntilChanged()
                          .ToProperty(this, t => t.PriceText, NoValueText)
                          .DisposeWith(CompositeDisposable);

        NavigateToOptionsCommand.DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial string PriceText { get; }

    [ObservableAsProperty]
    public partial string AmountText { get; }

    [ReactiveCommand]
    private void NavigateToOptions() => _navigationManager.NavigateTo("options/cellomanager");

    [ReactiveCommand]
    private void NavigateToCelloManager() => _navigationManager.NavigateTo("cellomanager");

    private static string FormatAmount(SpoolAmount amount)
        => amount == SpoolAmount.NotSet ? NoValueText : amount.Value.ToString(CultureInfo.CurrentCulture);

    private static string FormatPrice(SpoolPrice price)
        => price == SpoolPrice.NotSet ? NoValueText : $"{price.Value.ToString("N2", CultureInfo.CurrentCulture)} €";
}