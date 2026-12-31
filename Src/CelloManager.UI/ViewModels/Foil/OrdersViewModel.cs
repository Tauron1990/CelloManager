using System.Reactive.Disposables;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Flare.Abstractions;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

public sealed partial class OrdersViewModel : ViewModelBase
{
    private const string ClosedMessage = "Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.";
    private const string ChangedMessage = "Die Bestellung wurde inzwischen geändert. Bitte abbrechen und erneut „Abschließen“ wählen.";

    private readonly SerialDisposable _currentCustomOrder = new();
    private readonly SerialDisposable _currentDelivery = new();
    private readonly IOrderManager _orderManager;
    private readonly OrderMailViewModel _orderMail;
    private readonly ISnackbarService _snackbarService;
    private readonly ISpoolManager _spoolManager;
    private bool _openMailOnOrder;

    public OrdersViewModel(
        ErrorDispatcher errorDispatcher,
        IOrderManager orderManager,
        ISpoolManager spoolManager,
        IOrderMailManager orderMailManager,
        OrderMailViewModel orderMail,
        PdfDownloadViewModel pdfDownload,
        ISnackbarService snackbarService)
        : base(errorDispatcher)
    {
        _orderManager = orderManager;
        _spoolManager = spoolManager;
        _orderMail = orderMail;
        PdfDownload = pdfDownload;
        _snackbarService = snackbarService;
        _ = _currentDelivery.DisposeWith(CompositeDisposable);
        _ = _currentCustomOrder.DisposeWith(CompositeDisposable);
        orderMailManager.Settings.ObserveOnUserInterface().Subscribe(settings => _openMailOnOrder = settings.OpenOnOrder).DisposeWith(CompositeDisposable);

        _ordersHelper = orderManager
                       .Orders
                       .ObserveOnUserInterface()
                       .Transform(OrderModel.Create)
                       .ToCollection()
                       .Select(SortByTime)
                       .ToProperty(this, t => t.Orders, [])
                       .DisposeWith(CompositeDisposable);

        _ = CheckDeliveryCommand.DisposeWith(CompositeDisposable);
        _ = CancelDeliveryCommand.DisposeWith(CompositeDisposable);
        _ = OpenMailCommand.DisposeWith(CompositeDisposable);
        _ = OpenCustomOrderCommand.DisposeWith(CompositeDisposable);
        _ = CancelCustomOrderCommand.DisposeWith(CompositeDisposable);
    }

    /// <summary>Shared with the dashboard and the foil view, so that all buttons for PDFs are locked together.</summary>
    public PdfDownloadViewModel PdfDownload { get; }

    [ObservableAsProperty]
    public partial IReadOnlyList<OrderModel> Orders { get; }

    [Reactive]
    public partial DeliveryViewModel? Delivery { get; private set; }

    [Reactive]
    public partial bool IsDeliveryDialogOpen { get; set; }

    [Reactive]
    public partial CustomOrderViewModel? CustomOrder { get; private set; }

    [Reactive]
    public partial bool IsCustomOrderDialogOpen { get; set; }

    [ReactiveCommand]
    private void OpenCustomOrder()
    {
        CustomOrderViewModel order = new(ErrorDispatcher, _spoolManager, _orderManager, _snackbarService, _openMailOnOrder, PlaceCustomOrder);
        CustomOrder = order;
        _currentCustomOrder.Disposable = order;
        IsCustomOrderDialogOpen = true;
    }

    [ReactiveCommand]
    private void CancelCustomOrder() => IsCustomOrderDialogOpen = false;

    [ReactiveCommand]
    private void CheckDelivery(OrderModel order)
    {
        DeliveryViewModel delivery = new(order.Order, ErrorDispatcher, Book);
        Delivery = delivery;
        _currentDelivery.Disposable = delivery;
        IsDeliveryDialogOpen = true;
    }

    [ReactiveCommand]
    private void CancelDelivery() => IsDeliveryDialogOpen = false;

    [ReactiveCommand]
    private Task OpenMail(OrderModel order) => _orderMail.Open(order.Order.Id);

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task Book(DeliveryViewModel delivery)
    {
        delivery.Message = null;
        if(IsOutdated(delivery))
        {
            delivery.Message = ChangedMessage;
            return;
        }

        try
        {
            if(!await _orderManager.CompledOrder(delivery.Order, false, delivery.ToDelivered()).ConfigureAwait(true))
            {
                delivery.Message = ClosedMessage;
                return;
            }

            _snackbarService.Show("Die Lieferung wurde gebucht.", SnackbarSeverity.Success);

            // The answer may arrive after the dialog was opened for another order.
            if(ReferenceEquals(Delivery, delivery))
            {
                IsDeliveryDialogOpen = false;
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task PlaceCustomOrder(CustomOrderViewModel order)
    {
        // Read before the request, because the switch can still be changed while it runs.
        bool openMail = order.OpenMail;
        try
        {
            PendingOrder placed = await _orderManager.PlaceCustomOrder(order.ToPositions()).ConfigureAwait(true);
            _snackbarService.Show("Die Bestellung wurde angelegt.", SnackbarSeverity.Success);

            // The answer may arrive after the dialog was opened again.
            if(ReferenceEquals(CustomOrder, order))
            {
                IsCustomOrderDialogOpen = false;
            }

            if(openMail)
            {
                await _orderMail.Open(placed.Id).ConfigureAwait(true);
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    // Renaming a foil also changes its open orders. An order that is missing here is left to the server.
    private bool IsOutdated(DeliveryViewModel delivery)
    {
        OrderModel? current = Orders.FirstOrDefault(model => model.Order.Id == delivery.Order.Id);

        return current is not null
            && !current.Order.Spools
                       .SelectMany(list => list.Spools)
                       .Select(spool => spool.SpoolId)
                       .ToHashSet()
                       .SetEquals(delivery.Positions.Select(position => position.SpoolId));
    }

    private static IReadOnlyList<OrderModel> SortByTime(IReadOnlyCollection<OrderModel> orders)
        => [.. orders.OrderByDescending(order => order.Order.Time)];
}
