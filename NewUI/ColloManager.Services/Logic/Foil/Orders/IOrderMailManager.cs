using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace ColloManager.Services.Logic.Foil.Orders;

public interface IOrderMailManager
{
    /// <summary>The current settings, or the default ones while nothing is stored.</summary>
    IObservable<OrderMailSettings> Settings { get; }

    /// <summary>Checks and stores the settings. Returns the reason if they are invalid; the stored settings stay unchanged then.</summary>
    Task<ErrorMessage?> SaveSettings(OrderMailSettings settings);

    /// <summary>Renders the mail of an open order without changing anything.</summary>
    Task<OrderMailResult> CreateMail(EntityId orderId);
}
