using System.Text.Json.Serialization;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Jobs;

/// <param name="Id">Identifies the part within its job.</param>
/// <param name="Label">Label of the part, or null.</param>
/// <param name="FoilName">Name of the foil.</param>
/// <param name="FoilCategory">Category of the foil.</param>
/// <param name="Sides">Number of laminated sides, 1 or 2.</param>
/// <param name="Width">Width of the sheet in centimeters, across the foil.</param>
/// <param name="Length">Length of the sheet in centimeters, along the foil.</param>
/// <param name="Sheets">Number of sheets.</param>
/// <param name="Completed">Time of completion in UTC; null while the part is open. Only the server sets it.</param>
public sealed record JobPart(
    EntityId Id,
    string? Label,
    SpoolName FoilName,
    SpoolCategory FoilCategory,
    [property: JsonRequired] int Sides,
    [property: JsonRequired] decimal Width,
    [property: JsonRequired] decimal Length,
    [property: JsonRequired] int Sheets,
    DateTimeOffset? Completed = null) : IHasId
{
    /// <summary>The selected types of finishing. The texts stay as they are when the options change.</summary>
    public FinishingList Finishing { get; init => field = value ?? FinishingList.Empty; } = FinishingList.Empty;

    [JsonIgnore]
    public bool IsOpen => Completed is null;

    [JsonIgnore]
    public EntityId FoilId => SpoolData.CreateId(FoilName, FoilCategory);
}
