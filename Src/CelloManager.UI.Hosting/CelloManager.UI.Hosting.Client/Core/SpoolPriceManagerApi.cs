using System.Reactive;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class SpoolPriceManagerApi(IEventApi events, ISpoolPriceManagerApi api) : ISpoolPriceManager
{
    public IObservable<SpoolPrice> CompledPrice => events.CompledPrice;

    public IObservable<RollLengthList> RollLengths => throw new NotImplementedException();

    public async Task<Maybe<PriceDefinition>> Find(PriceName name)
    {
        PriceDefinition? definition = await api.Find(name).ConfigureAwait(false);
        if(definition is null)
        {
            return Unit.Default;
        }

        return definition;
    }

    public Task Update(PriceDefinition definition)
        => api.Update(definition);
}