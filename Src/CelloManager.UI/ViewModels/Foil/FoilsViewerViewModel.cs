using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using Flare.Abstractions;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

public sealed partial class FoilsViewerViewModel : ViewModelBase
{
    private readonly IOrderManager _orderManager;
    private readonly OrderMailViewModel _orderMail;
    private readonly ISnackbarService _snackbarService;
    private bool _openMailOnOrder;

    public FoilsViewerViewModel(
        ErrorDispatcher errorDispatcher,
        ISpoolManager spoolManager,
        IStockHistoryManager stockHistoryManager,
        IOrderManager orderManager,
        IOrderMailManager orderMailManager,
        OrderMailViewModel orderMail,
        PdfDownloadViewModel pdfDownload,
        ISnackbarService snackbarService)
        : base(errorDispatcher)
    {
        _orderManager = orderManager;
        _orderMail = orderMail;
        PdfDownload = pdfDownload;
        _snackbarService = snackbarService;
        _ = PlaceOrderCommand.DisposeWith(CompositeDisposable);
        orderMailManager.Settings.ObserveOnUserInterface().Subscribe(settings => _openMailOnOrder = settings.OpenOnOrder).DisposeWith(CompositeDisposable);

        IObservableCache<StockHistoryFoil, EntityId> history = stockHistoryManager.Foils.ObserveOnUserInterface().AsObservableCache().DisposeWith(CompositeDisposable);

        // The inline update keeps the view model whose command is still running when its own booking arrives.
        _categoriesHelper = spoolManager
                           .CurrentSpools
                           .ObserveOnUserInterface()
                           .TransformWithInlineUpdate(model => new FoilViewModel(model, history, errorDispatcher), (foil, model) => foil.Update(model))
                           .DisposeMany()
                           .ToCollection()
                           .Select(GroupByCategory)
                           .ToProperty(this, t => t.Categories, [])
                           .DisposeWith(CompositeDisposable);
    }

    /// <summary>Shared with the dashboard and the orders page, so that all buttons for PDFs are locked together.</summary>
    public PdfDownloadViewModel PdfDownload { get; }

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
            if(await _orderManager.PlaceOrder().ConfigureAwait(true) is PendingOrder order)
            {
                _snackbarService.Show("Die Bestellung wurde angelegt.", SnackbarSeverity.Success);
                if(_openMailOnOrder)
                {
                    await _orderMail.Open(order.Id).ConfigureAwait(true);
                }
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

    private IObservable<bool> CanPlaceOrder() => _orderManager.CanOrder.ObserveOnUserInterface().StartWith(false);

    private static IReadOnlyList<FoilCategoryModel> GroupByCategory(IReadOnlyCollection<FoilViewModel> foils)
        =>
        [
            .. foils
              .GroupBy(foil => foil.Model.Category)
              .OrderBy(group => group.Key, ReadySpoolSorter.CategorySorter)
              .Select(group => new FoilCategoryModel(group.Key.Value, [.. group.OrderBy(foil => foil.Model, ReadySpoolSorter.ModelSorter)])),
        ];
}