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
    private const string NoPriceText = "–";

    private readonly NavigationManager _navigationManager;

    public DashboardViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager, ISpoolPriceManager spoolPriceManager, NavigationManager navigationManager)
        : base(errorDispatcher)
    {
        _navigationManager = navigationManager;

        _spoolAmountHelper = spoolManager
                            .Count
                            .DistinctUntilChanged()
                            .ToProperty(this, t => t.SpoolAmount)
                            .DisposeWith(CompositeDisposable);

        _priceTextHelper = spoolPriceManager
                          .CompledPrice
                          .Select(FormatPrice)
                          .DistinctUntilChanged()
                          .ToProperty(this, t => t.PriceText, NoPriceText)
                          .DisposeWith(CompositeDisposable);

        NavigateToOptionsCommand.DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial string PriceText { get; }

    [ObservableAsProperty]
    public partial SpoolAmount SpoolAmount { get; }

    [ReactiveCommand]
    private void NavigateToOptions() => _navigationManager.NavigateTo("options/cellomanager");

    [ReactiveCommand]
    private void NavigateToCelloManager() => _navigationManager.NavigateTo("cellomanager");

    private static string FormatPrice(SpoolPrice price)
        => price == SpoolPrice.NotSet ? NoPriceText : $"{price.Value.ToString("N2", CultureInfo.CurrentCulture)} €";
}