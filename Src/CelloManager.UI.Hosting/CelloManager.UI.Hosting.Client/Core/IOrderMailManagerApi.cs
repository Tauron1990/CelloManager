using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IOrderMailManagerApi
{
    [Get("/create/{orderId}")]
    Task<OrderMail> CreateMail(EntityId orderId);

    [Post("/settings")]
    Task SaveSettings([Body] OrderMailSettings settings);
}
