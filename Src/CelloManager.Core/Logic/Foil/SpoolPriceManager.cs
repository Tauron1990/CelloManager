using System.Reactive;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using DynamicData;
using DynamicData.Kernel;
using PriceName = ColloManager.Services.Data.PriceName;
using SpoolPrice = ColloManager.Services.Data.SpoolPrice;

namespace CelloManager.Core.Logic.Foil;

public sealed class SpoolPriceManager : ISpoolPriceManager
{
    private readonly SpoolRepository _repository;

    public SpoolPriceManager(SpoolRepository repository)
    {
        _repository = repository;
        CompledPrice = repository.Prices
                                 .Group(d => d.Name)
                                 .Synchronize()
                                 .Transform(g => new SpoolPriceModel(g, repository.Spools))
                                 .DisposeMany()
                                 .QueryWhenChanged()
                                 .Select(query => query.Items.Select(m => m.Price.StartWith(0)).CombineLatest(list => SpoolPrice.From(list.Sum(sp => sp))))
                                 .Switch();
    }

    public IObservable<SpoolPrice> CompledPrice { get; }

    public IObservable<RollLengthList> RollLengths => _repository.PriceList.Select(RollLengthList.Create).DistinctUntilChanged();

    public Task<Maybe<PriceDefinition>> Find(PriceName name)
    {
        Maybe<PriceDefinition> result;
        Optional<PriceDefinition> lookUp = _repository.TryFindPrice(name);
        if(lookUp.HasValue)
        {
            result = lookUp.Value;
        }
        else
        {
            result = Unit.Default;
        }

        return Task.FromResult(result);
    }

    public async Task Update(PriceDefinition definition) => await _repository.UpdatePrice(definition).ConfigureAwait(false);
}