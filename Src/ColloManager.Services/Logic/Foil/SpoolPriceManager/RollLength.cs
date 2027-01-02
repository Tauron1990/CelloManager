using System.Text.Json.Serialization;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.SpoolPriceManager;

/// <param name="Category">The category whose foils have this length.</param>
/// <param name="Meters">Length of a roll in meters.</param>
public sealed record RollLength(SpoolCategory Category, [property: JsonRequired] decimal Meters);
