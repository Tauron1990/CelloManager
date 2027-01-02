using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.SpoolPriceManager;

public interface ISpoolPriceManager
{
    IObservable<SpoolPrice> CompledPrice { get; }

    /// <summary>The lengths of the rolls by category. Starts with the current list, also if it is empty.</summary>
    IObservable<RollLengthList> RollLengths { get; }

    Task<Maybe<PriceDefinition>> Find(PriceName name);
    Task Update(PriceDefinition definition);
}