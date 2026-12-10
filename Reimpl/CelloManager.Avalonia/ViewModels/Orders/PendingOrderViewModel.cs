using System;
using System.Globalization;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading.Tasks;
using Avalonia.Threading;
using CelloManager.Core.Data;
using CelloManager.Core.Printing;
using CelloManager.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;
using ThingLing.Controls;

namespace CelloManager.ViewModels.Orders;

public sealed partial class PendingOrderViewModel(PendingOrder order, IServiceProvider serviceProvider, Action<PendingOrder, bool> commit, MainWindowProvider provider)
    : ViewModelBase
{
    private readonly BehaviorSubject<bool> _canPrint = new(value: true);
    private readonly ErrorDispatcher _errors = serviceProvider.GetRequiredService<ErrorDispatcher>();
    private readonly ILogger<PendingOrderViewModel> _logger = serviceProvider.GetRequiredService<ILogger<PendingOrderViewModel>>();

    public PendingOrder Order { get; } = order;

    public string TimeOfOrder { get; } = order.Time.ToString("f", CultureInfo.CurrentUICulture);

    [ReactiveCommand]
    private void Commit() => commit(Order, false);

    [ReactiveCommand]
    private async Task Delete()
    {
        MessageBoxResult result = await MessageBox.ShowAsync(provider.MainWindow, "Soll die Bestellung Gelöscht werden?", "Löschen", MessageBoxButton.YesNo, MessageBoxImage.Warning).ConfigureAwait(true);

        if (result == MessageBoxResult.Yes)
        {
            commit(Order, true);
        }
    }
    
    private IObservable<bool> CanPrint() => _canPrint.ObserveOn(RxSchedulers.MainThreadScheduler);

    [ReactiveCommand(CanExecute = nameof(CanPrint))]
    private async Task Print()
    {
        try
        {
            await PrintBuilder.PrintPendingOrder(Order, Dispatcher.UIThread, serviceProvider, null).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            _logger.LogError(new EventId(5002, "OrderPrintCommandFailed"), e, "Order print command failed before the print workflow handled the error");
            _errors.Send(e);
        }
    }
}