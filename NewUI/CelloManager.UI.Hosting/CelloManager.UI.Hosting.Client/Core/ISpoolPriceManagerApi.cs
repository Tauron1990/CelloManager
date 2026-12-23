using System.Reactive;
using ColloManager.Services;
using ColloManager.Services.Data;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface ISpoolPriceManagerApi
{
    [Get("/price/{name}")]
    Task<Maybe<PriceDefinition>> Find(PriceName name);
    
    [Post("/update")]
    Task<Unit> Update([Body]PriceDefinition definition);
}