using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class OrderLevelManagerApi(IEventApi events, IOrderLevelManagerApi api) : IOrderLevelManager
{
    public IObservable<OrderLevelSettings> Settings => throw new NotImplementedException();

    public Task<ErrorMessage?> SaveSettings(OrderLevelSettings settings) => throw new NotImplementedException();
}
