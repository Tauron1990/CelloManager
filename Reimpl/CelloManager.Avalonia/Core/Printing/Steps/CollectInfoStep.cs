using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using CelloManager.Core.Data;
using CelloManager.Core.Printing.Workflow;

namespace CelloManager.Core.Printing.Steps;

public sealed class CollectInfoStep : PrinterStep
{
    public override ValueTask<StepId> OnExecute(PrinterContext context)
    {
        PendingOrder order = GetOrThrow(context, static c => c.Order);

        var pageSpools = new List<OrderedSpoolList>();

        foreach (OrderedSpoolList orderedSpoolList in order.Spools)
        {
            if (orderedSpoolList.Spools.Count > 20)
            {
                SplitList(orderedSpoolList, pageSpools);
            }
            else
            {
                pageSpools.Add(orderedSpoolList);
            }

            while (pageSpools.Count >= 2)
            {
                context.Pages = context.Pages.Add(order.ToPrintPage(pageSpools.Take(2)));
                pageSpools.RemoveRange(0, 2);
            }
        }

        if (pageSpools.Count != 0)
        {
            context.AddPage(order.ToPrintPage(pageSpools));
        }

        return ValueTask.FromResult(StepId.None);
    }

    private static void SplitList(OrderedSpoolList orderedSpoolList, List<OrderedSpoolList> pageSpools)
    {
        ImmutableList<OrderedSpool> spools = orderedSpoolList.Spools;
        while (spools.Count > 30)
        {
            pageSpools.Add(orderedSpoolList with { Spools = spools.Take(30).ToImmutableList() });
            spools = spools.RemoveRange(0, 30);
        }

        if (spools.Count != 0)
        {
            pageSpools.Add(orderedSpoolList with { Spools = spools });
        }
    }
}