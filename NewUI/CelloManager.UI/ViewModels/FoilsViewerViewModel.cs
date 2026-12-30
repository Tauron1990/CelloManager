using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Flare.Abstractions;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels;

public sealed partial class FoilsViewerViewModel : ViewModelBase
{
    private readonly IOrderManager _orderManager;
    private readonly ISnackbarService _snackbarService;

    public FoilsViewerViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager, IOrderManager orderManager, ISnackbarService snackbarService)
        : base(errorDispatcher)
    {
        _orderManager = orderManager;
        _snackbarService = snackbarService;
        _ = PlaceOrderCommand.DisposeWith(CompositeDisposable);

        // The inline update keeps the view model whose command is still running when its own booking arrives.
        _categoriesHelper = spoolManager
                           .CurrentSpools
                           .TransformWithInlineUpdate(model => new FoilViewModel(model, errorDispatcher), (foil, model) => foil.Update(model))
                           .DisposeMany()
                           .ToCollection()
                           .Select(GroupByCategory)
                           .ToProperty(this, t => t.Categories, [])
                           .DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial IReadOnlyList<FoilCategoryModel> Categories { get; }

    [Reactive]
    public partial string? SelectedCategory { get; set; }

    [ReactiveCommand(CanExecute = nameof(CanPlaceOrder))]
    private async Task PlaceOrder()
    {
        // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
        try
        {
            if(await _orderManager.PlaceOrder().ConfigureAwait(true) is PendingOrder)
            {
                _snackbarService.Show("Die Bestellung wurde angelegt.", SnackbarSeverity.Success);
            }
            else
            {
                _snackbarService.Show("Es gibt nichts zu bestellen.", SnackbarSeverity.Info);
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private IObservable<bool> CanPlaceOrder() => _orderManager.CanOrder.StartWith(false);

    private static IReadOnlyList<FoilCategoryModel> GroupByCategory(IReadOnlyCollection<FoilViewModel> foils)
        =>
        [
            .. foils
              .GroupBy(foil => foil.Model.Category)
              .OrderBy(group => group.Key, ReadySpoolSorter.CategorySorter)
              .Select(group => new FoilCategoryModel(group.Key.Value, [.. group.OrderBy(foil => foil.Model, ReadySpoolSorter.ModelSorter)])),
        ];
}