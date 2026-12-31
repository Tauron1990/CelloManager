using System.Globalization;
using ColloManager.Services;
using ColloManager.Services.Data;

namespace CelloManager.UI.ViewModels.Foil;

public sealed record OrderModel(PendingOrder Order, string Title, string Total, IReadOnlyList<OrderCategoryModel> Categories)
{
    public static OrderModel Create(PendingOrder order)
    {
        int total = order.Spools.SelectMany(list => list.Spools).Sum(spool => spool.Amount.Value);

        return new OrderModel(
            order,
            $"Bestellung vom {order.Time.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)}",
            total == 1 ? "1 Rolle" : $"{total} Rollen",
            [
                .. order.Spools
                        .OrderBy(list => list.Category, ReadySpoolSorter.CategorySorter)
                        .Select(CreateCategory),
            ]);
    }

    private static OrderCategoryModel CreateCategory(OrderedSpoolList list)
        => new(
            list.Category.Value,
            [
                .. list.Spools
                       .OrderBy(spool => spool.Name, ReadySpoolSorter.NameSorter)
                       .Select(spool => $"{spool.Name.Value}: {spool.Amount.Value}"),
            ]);
}
