using System.Reactive;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class SpoolPriceManagerApi(IEventApi events, ISpoolPriceManagerApi api) : ISpoolPriceManager
{
    public IObservable<SpoolPrice> CompledPrice => events.CompledPrice;

    public async Task<Maybe<PriceDefinition>> Find(PriceName name) 
        => await api.Find(name).ConfigureAwait(false);

    public Task<Unit> Update(PriceDefinition definition) 
        => api.Update(definition);
}