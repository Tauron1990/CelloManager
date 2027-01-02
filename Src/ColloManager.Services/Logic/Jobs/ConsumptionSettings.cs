using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Jobs;

/// <summary>How the consumption of all jobs is calculated. The type name is part of the stored data.</summary>
/// <param name="WastePercent">Surcharge for waste in percent, which is added to the calculated consumption.</param>
public sealed record ConsumptionSettings([property: JsonRequired] decimal WastePercent)
{
    public const int MaxWastePercent = 100;

    public static ConsumptionSettings Default { get; } = new(0);

    /// <summary>Returns the reason for the user why the value must not be used, or null if it is valid.</summary>
    public string? FindProblem() => throw new NotImplementedException();
}
