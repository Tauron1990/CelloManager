using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.SpoolPriceManager;

public interface ISpoolPriceManager
{
    IObservable<SpoolPrice> CompledPrice { get; }
    Task<Maybe<PriceDefinition>> Find(PriceName name);
    Task Update(PriceDefinition definition);
}