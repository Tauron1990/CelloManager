using System.Diagnostics.CodeAnalysis;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.Orders;

/// <summary>One foil of a custom order. The server derives the id, so that a client cannot send one that does not match the name.</summary>
public sealed record OrderPosition(SpoolName Name, SpoolCategory Category, SpoolAmount Amount)
{
    public const int MaxAmount = short.MaxValue - 1;

    public static bool AreValid([NotNullWhen(true)] IReadOnlyCollection<OrderPosition?>? positions)
        => positions is { Count: > 0 }
        && positions.All(IsValid)
        && positions.Select(position => SpoolData.CreateId(position!.Name, position.Category)).Distinct().Count() == positions.Count;

    // Missing JSON properties and the instances Empty and NotSet pass the deserialization.
    private static bool IsValid(OrderPosition? position)
        => position is not null
        && !string.IsNullOrEmpty(position.Name?.Value)
        && !string.IsNullOrEmpty(position.Category?.Value)
        && position.Amount.IsInitialized()
        && position.Amount.Value is >= 1 and <= MaxAmount;
}
