using System;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;

namespace CelloManager.ViewModels.Orders;

public sealed class OrderDisplayViewModel(OrderManager manger, IServiceProvider serviceProvider, MainWindowViewModel model, ErrorDispatcher errorDispatcher)
    : ViewModelBase,ITabInfoProvider
{
    public OrderDisplayListViewModel CurrentContent { get; } = new(manger.Orders, serviceProvider, manger, model, errorDispatcher);

    public string Title => "Bestellungen";
    
    public bool CanClose => true;
}