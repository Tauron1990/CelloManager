using System.Reactive;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic;
using DynamicData;
using DynamicData.Kernel;
using PriceName = ColloManager.Services.Data.PriceName;
using SpoolPrice = ColloManager.Services.Data.SpoolPrice;

namespace CelloManager.Core.Logic;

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

    public Optional<PriceDefinition> Find(PriceName name)
        => _repository.TryFindPrice(name);

    public async Task<Unit> Update(PriceDefinition? definition)
    {
        await Task.Run(() => _repository.UpdatePrice(definition)).ConfigureAwait(false);
        return Unit.Default;
    }
}