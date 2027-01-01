using System.Globalization;
using ColloManager.Services.Logic.Foil.StockHistory;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>One row of the history.</summary>
public sealed record StockMovementModel(long Number, string TimeText, string Foil, string Kind, string AmountText, int Stock)
{
    public static StockMovementModel Create(StockMovement movement, TimeZoneInfo timeZone)
        => new(
            movement.Number,
            TimeZoneInfo.ConvertTime(movement.Time, timeZone).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
            $"{movement.Category.Value} {movement.Name.Value}",
            GetName(movement.Kind),
            movement.Amount.ToString("+0;\u22120;0", CultureInfo.InvariantCulture),
            movement.Stock);

    private static string GetName(StockMovementKind kind)
        => kind switch
        {
            StockMovementKind.Withdrawal => "Entnahme",
            StockMovementKind.Receipt => "Zugang",
            StockMovementKind.ReversedWithdrawal or StockMovementKind.ReversedReceipt => "Rücknahme",
            StockMovementKind.Return => "Rückgabe",
            StockMovementKind.Delivery => "Lieferung",
            StockMovementKind.Correction => "Korrektur",
            StockMovementKind.Import => "Import",
            StockMovementKind.InitialStock => "Anfangsbestand",
            StockMovementKind.Deletion => "Löschung",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown kind of movement."),
        };
}
