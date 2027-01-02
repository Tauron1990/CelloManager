using ColloManager.Services.Logic.Foil.SpoolPriceManager;

namespace ColloManager.Services.Logic.Jobs;

/// <summary>How much foil a part needs, not rounded. It is only calculated, never stored or booked.</summary>
/// <param name="Meters">Consumption in meters.</param>
/// <param name="Rolls">Consumption in rolls, or null if the length of a roll is unknown.</param>
public sealed record JobConsumption(decimal Meters, decimal? Rolls)
{
    /// <summary>Expects one lane of sheets without gaps or overlaps. The width of the sheet does not count.</summary>
    public static JobConsumption Calculate(JobPart part, ConsumptionSettings settings, RollLengthList rollLengths)
    {
        decimal meters = part.Length / 100 * part.Sheets * part.Sides * (1 + settings.WastePercent / 100);
        return new JobConsumption(meters, meters / rollLengths.Find(part.FoilCategory));
    }
}
