using System.Reactive;
using ColloManager.Services.Data;
using DynamicData.Kernel;

namespace ColloManager.Services.Logic;

public interface ISpoolPriceManager
{
    IObservable<SpoolPrice> CompledPrice { get; }
    Optional<PriceDefinition> Find(PriceName name);
    Task<Unit> Update(PriceDefinition? definition);
}