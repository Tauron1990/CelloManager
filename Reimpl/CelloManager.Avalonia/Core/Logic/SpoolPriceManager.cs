using System;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Threading.Tasks;
using CelloManager.Core.Data;
using DynamicData;

namespace CelloManager.Core.Logic;

public class SpoolPriceManager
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
                                 .Select(query => query.Items.Select(m => m.Price.StartWith(0)).CombineLatest(list => new SpoolPrice(list.Sum(sp => sp))))
                                 .Switch();
    }

    public IObservable<SpoolPrice> CompledPrice { get; }

    public DynamicData.Kernel.Optional<PriceDefinition> Find(PriceName name)
        => _repository.TryFindPrice(name);

    public async Task<Unit> Update(PriceDefinition? definition)
    {
        await Task.Run(() => _repository.UpdatePrice(definition)).ConfigureAwait(false);
        return Unit.Default;
    }
}