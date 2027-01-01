using ColloManager.Services.Logic.Foil.SpoolManager;

namespace ColloManager.Services.Logic.Foil.Orders;

public interface IOrderLevelManager
{
    /// <summary>The current levels sorted by needed amount, or the default ones while nothing valid is stored.</summary>
    IObservable<OrderLevelSettings> Settings { get; }

    /// <summary>Checks, sorts and stores the levels. Returns the reason if they are invalid; the stored levels stay unchanged then.</summary>
    Task<ErrorMessage?> SaveSettings(OrderLevelSettings settings);
}
