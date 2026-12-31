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

    /// <summary>Returns the order with the spool under its new name and category, or this order if it does not contain the spool.</summary>
    public PendingOrder RenameSpool(EntityId oldId, SpoolData renamed)
    {
        OrderedSpool[] spools = [.. Spools.SelectMany(list => list.Spools)];
        if(spools.All(spool => spool.SpoolId != oldId))
        {
            return this;
        }

        // The order may already contain the new name, for example of a spool that was deleted before the renaming.
        int amount = spools.Where(spool => spool.SpoolId == oldId || spool.SpoolId == renamed.Id).Sum(spool => spool.Amount.Value);
        IEnumerable<OrderedSpool> positions = spools.Where(spool => spool.SpoolId != oldId && spool.SpoolId != renamed.Id)
                                                    .Append(new OrderedSpool(renamed.Id, renamed.Category, renamed.Name, amount));

        return this with
               {
                   Spools =
                   [
                       .. positions.GroupBy(spool => spool.Category)
                                   .Select(group => new OrderedSpoolList(group.Key, [.. group.OrderBy(spool => spool.Name, ReadySpoolSorter.NameSorter)])),
                   ],
               };
    }
}