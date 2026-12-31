using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.Orders;

/// <summary>One foil of a custom order. The server derives the id, so that a client cannot send one that does not match the name.</summary>
public sealed record OrderPosition(SpoolName Name, SpoolCategory Category, SpoolAmount Amount);
