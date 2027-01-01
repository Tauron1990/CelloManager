using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Components;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>Opens the mail of an order in the mail program, or shows it in a dialog if it does not fit into a link.</summary>
public sealed partial class OrderMailViewModel : ViewModelBase
{
    private readonly NavigationManager _navigationManager;
    private readonly IOrderMailManager _orderMailManager;

    public OrderMailViewModel(ErrorDispatcher errorDispatcher, IOrderMailManager orderMailManager, NavigationManager navigationManager)
        : base(errorDispatcher)
    {
        _orderMailManager = orderMailManager;
        _navigationManager = navigationManager;

        _ = CloseCommand.DisposeWith(CompositeDisposable);
    }

    /// <summary>The mail shown in the dialog.</summary>
    [Reactive]
    public partial OrderMail? Mail { get; private set; }

    [Reactive]
    public partial bool IsDialogOpen { get; set; }

    /// <summary>Reports every problem itself and never throws, so that callers can use it after their own work.</summary>
    public async Task Open(EntityId orderId)
    {
        try
        {
            switch (await _orderMailManager.CreateMail(orderId).ConfigureAwait(true))
            {
                case OrderMail mail:
                    Show(mail);
                    break;
                case ErrorMessage error:
                    ErrorDispatcher.Send(error);
                    break;
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    /// <summary>Opens the link of the mail, or the dialog if the text does not fit into it.</summary>
    public void Show(OrderMail mail)
    {
        if(mail.IsBodyInLink)
        {
            _navigationManager.NavigateTo(mail.Link);
            return;
        }

        Mail = mail;
        IsDialogOpen = true;
    }

    [ReactiveCommand]
    private void Close() => IsDialogOpen = false;
}
