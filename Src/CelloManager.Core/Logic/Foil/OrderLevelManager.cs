using CelloManager.Core.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Foil;

/// <summary>Stores the order levels.</summary>
public sealed class OrderLevelManager(OptionsRepository options, ILogger<OrderLevelManager> logger) : IOrderLevelManager
{
    /// <summary>The key of the stored levels; changing it loses them.</summary>
    public const string OptionKey = "OrderLevels";

    public IObservable<OrderLevelSettings> Settings => throw new NotImplementedException();

    public Task<ErrorMessage?> SaveSettings(OrderLevelSettings settings) => throw new NotImplementedException();
}
