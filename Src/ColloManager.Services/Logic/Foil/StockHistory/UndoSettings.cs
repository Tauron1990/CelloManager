using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Foil.StockHistory;

/// <summary>How long the opposite booking takes a booking back; 0 means never. The type name is part of the stored data.</summary>
public sealed record UndoSettings([property: JsonRequired] int Minutes)
{
    public const int MaxMinutes = 60;

    public static UndoSettings Default { get; } = new(5);

    /// <summary>Returns the reason for the user why the value must not be used, or null if it is valid.</summary>
    public string? FindProblem()
        => Minutes is >= 0 and <= MaxMinutes ? null : $"Der Wert muss zwischen 0 und {MaxMinutes} liegen.";
}
