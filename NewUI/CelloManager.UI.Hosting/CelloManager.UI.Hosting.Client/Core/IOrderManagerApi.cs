using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IOrderManagerApi
{
    [Get("/")]
    Task<PendingOrder> GetAll();

    [Post("/place-order")]
    Task<bool> PlaceOrder();

    [Post("/compled")]
    Task CompledOrder([Body] CompledOrderRequest request);
}