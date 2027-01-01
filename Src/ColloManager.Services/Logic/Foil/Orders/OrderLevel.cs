namespace ColloManager.Services.Logic.Foil.Orders;

/// <summary>One order level: it applies from a needed amount on, up to the next level.</summary>
/// <param name="MinNeed">The needed amount from which the level applies.</param>
/// <param name="Missing">The number of missing rolls from which a foil is ordered.</param>
public sealed record OrderLevel(int MinNeed, int Missing);
