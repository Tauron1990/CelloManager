using System.Collections.Immutable;
using System.Globalization;

namespace ColloManager.Services.Data;

public sealed record PendingOrder(EntityId Id, ImmutableList<OrderedSpoolList> Spools, DateTimeOffset Time) : IHasId
{
    public static PendingOrder New(IEnumerable<SpoolData> spools, Func<SpoolData, SpoolAmount> amountSelector)
    {
        return new PendingOrder(
            EntityId.CreateNew(),
            ImmutableList<OrderedSpoolList>.Empty
                                           .AddRange(
                                                spools
                                                   .GroupBy(s => s.Category.ToString(CultureInfo.InvariantCulture), StringComparer.Ordinal)
                                                   .Select(
                                                        g => new OrderedSpoolList(
                                                            g.Key,
                                                            [
                                                                .. g.OrderBy(d => d.Name, ReadySpoolSorter.NameSorter)
                                                                    .Select(sd => new OrderedSpool(sd.Id, sd.Category, sd.Name, amountSelector(sd))),
                                                            ]))),
            DateTimeOffset.Now);
    }
}