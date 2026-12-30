using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;

namespace CelloManager.Core.Logic.Foil;

/// <summary>Turns an order into a mail with the template of the settings.</summary>
public static class OrderMailRenderer
{
    /// <summary>Longer links are cut or ignored by some browsers and mail programs.</summary>
    public const int MaxLinkLength = 2000;

    /// <summary>Returns the mail, or an error with a reason for the user.</summary>
    public static OrderMailResult Render(OrderMailSettings settings, PendingOrder order) => throw new NotImplementedException();
}
