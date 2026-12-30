using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class OrderMailManagerApi(IEventApi events, IOrderMailManagerApi api) : IOrderMailManager
{
    public IObservable<OrderMailSettings> Settings => throw new NotImplementedException();

    public Task<ErrorMessage?> SaveSettings(OrderMailSettings settings) => throw new NotImplementedException();

    public Task<OrderMailResult> CreateMail(EntityId orderId) => throw new NotImplementedException();
}
