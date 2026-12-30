using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Foil;

public sealed class OrderMailManager(OptionsRepository options, SpoolRepository spools, ILogger<OrderMailManager> logger) : IOrderMailManager
{
    /// <summary>The key of the stored settings; changing it loses them.</summary>
    public const string OptionKey = "OrderMail";

    public IObservable<OrderMailSettings> Settings => throw new NotImplementedException();

    public Task<ErrorMessage?> SaveSettings(OrderMailSettings settings) => throw new NotImplementedException();

    public Task<OrderMailResult> CreateMail(EntityId orderId) => throw new NotImplementedException();
}
