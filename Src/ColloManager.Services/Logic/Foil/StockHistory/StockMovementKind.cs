namespace ColloManager.Services.Logic.Foil.StockHistory;

/// <summary>The reason of a change of the stock. The numbers are stored in the database and must never change.</summary>
public enum StockMovementKind
{
    Withdrawal = 1,
    Receipt = 2,
    ReversedWithdrawal = 3,
    ReversedReceipt = 4,
    Return = 5,
    Delivery = 6,
    Correction = 7,
    Import = 8,
    InitialStock = 9,
    Deletion = 10,
}
