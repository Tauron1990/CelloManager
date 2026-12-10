using System;
using System.Collections.Generic;
using CelloManager.ViewModels.Orders;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;

namespace CelloManager.Views.Orders;

public partial class PendingOrderView : ReactiveUserControl<PendingOrderViewModel>
{
    public PendingOrderView()
    {
        InitializeComponent();

        this.WhenActivated(Init);
    }

    private IEnumerable<IDisposable> Init()
    {
        if (ViewModel is null)
        {
            throw new InvalidOperationException($"No ViewModel {nameof(PendingOrderView)}");
        }

        yield return this.OneWayBind(ViewModel, m => m.TimeOfOrder, v => v.OrderTime.Text);
        SpoolList.ItemsSource = ViewModel.Order.Spools;

        yield return this.BindCommand(ViewModel, m => m.PrintCommand, v => v.PrintOrder);
        yield return this.BindCommand(ViewModel, m => m.CommitCommand, v => v.Commit);
        yield return this.BindCommand(ViewModel, m => m.DeleteCommand, v => v.Delete);
    }
}