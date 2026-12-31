using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IOrderManagerApi
{
    [Post("/place-order")]
    Task<PendingOrder?> PlaceOrder();

    [Post("/compled")]
    Task CompledOrder([Body] CompledOrderRequest request);
}