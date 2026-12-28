using ColloManager.Services.Data;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface ISpoolPriceManagerApi
{
    [Get("/price/{name}")]
    Task<PriceDefinition?> Find(PriceName name);
    
    [Post("/update")]
    Task Update([Body]PriceDefinition definition);
}