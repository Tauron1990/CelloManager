using System;
using System.Collections.Generic;
using CelloManager.ViewModels.Orders;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;

namespace CelloManager.Views.Orders;

public partial class OrderDisplayListView : ReactiveUserControl<OrderDisplayListViewModel>
{
    public OrderDisplayListView()
    {
        InitializeComponent();

        this.WhenActivated(Init);
    }

    private IEnumerable<IDisposable> Init()
    {
        yield return this.OneWayBind(ViewModel, m => m.Orders, v => v.OrdersDisplay.ItemsSource);
    }
}