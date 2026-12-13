using System;
using System.Collections.ObjectModel;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;
using CelloManager.ViewModels.SpoolDisplay;
using DynamicData;
using ReactiveUI.Reactive;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.ViewModels.Orders;

[Disposable]
public sealed partial class OrderDisplayListViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _mainWindow;
    private readonly OrderManager _manger;
    
    [Dispose]
    private readonly IDisposable _subscription;

    public OrderDisplayListViewModel(
        IObservable<IChangeSet<PendingOrder, EntityId>> orders,
        IServiceProvider serviceProvider,
        OrderManager manger,
        MainWindowViewModel mainWindow,
        ErrorDispatcher errorDispatcher)
    {
        _manger = manger;
        _mainWindow = mainWindow;
        _subscription = orders
                       .Transform(po => new PendingOrderViewModel(po, serviceProvider, DoCompledOrder, mainWindow.WindowProvider))
                       .DisposeMany()
                       .ObserveOn(RxSchedulers.MainThreadScheduler)
                       .Bind(out ReadOnlyObservableCollection<PendingOrderViewModel> list)
                       .DurableSubscribe(errorDispatcher);

        Orders = list;
    }

    public ReadOnlyObservableCollection<PendingOrderViewModel> Orders { get; }

    private void DoCompledOrder(PendingOrder order, bool skipApplying)
    {
        ThrowIfDisposed();
        
        _manger.CompledOrder(order, skipApplying);
        _mainWindow.DisplayTab<SpoolDisplayViewModel>();
    }
}