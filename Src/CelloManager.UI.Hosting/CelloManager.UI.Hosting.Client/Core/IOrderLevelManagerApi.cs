using ColloManager.Services.Logic.Foil.Orders;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IOrderLevelManagerApi
{
    [Put("/settings")]
    Task SaveSettings([Body] OrderLevelSettings settings);
}
