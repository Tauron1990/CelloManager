using System.Globalization;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using DynamicData;
using DynamicData.Aggregation;
using EntityId = ColloManager.Services.Data.EntityId;
using PriceName = ColloManager.Services.Data.PriceName;
using SpoolPrice = ColloManager.Services.Data.SpoolPrice;

namespace CelloManager.Core.Logic.Foil;

public sealed class SpoolPriceModel
{
    public SpoolPriceModel(IGroup<PriceDefinition, EntityId, PriceName> group, IObservable<IChangeSet<SpoolData, EntityId>> spools)
    {
        Price = spools
               .Synchronize()
               .Filter(s => string.Equals(s.Category, group.Key, StringComparison.Ordinal))
               .Transform(d => (Data: d, Price: group.Cache.Items.SingleOrDefault()))
               .Filter(p => p.Price is not null && p.Price.Price > 0 && p.Price.Lenght > 0)
               .Transform(p => (p.Data.Amount, Weith: ExtractFromName(p.Data.Name), p.Price))
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                #pragma warning disable S1244
               .Filter(p => p.Amount > 0 && p.Weith != -1)
                #pragma warning restore S1244
               .Sum(p => p.Weith / 100 * p.Price!.Lenght * p.Amount * p.Price.Price)
               .InvalidateWhen(group.Cache.Connect())
               .Select(SpoolPrice.From);
    }

    public IObservable<SpoolPrice> Price { get; }

    private static double ExtractFromName(string name)
    {
        ReadOnlySpan<char> str = name.AsSpan();
        int largeCount = name.Count(char.IsDigit) + name.Count(c => c == ',');

        if(double.TryParse(str[..largeCount], NumberStyles.Any, GermanCulture.Culture, out double number))
        {
            return number;
        }

        return -1;
    }
}