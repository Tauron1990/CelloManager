using System.Reactive.Linq;
using CelloManager.UI.ViewModels.Foil;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>The foils for the list of the jobs and for the form.</summary>
internal static class JobFoils
{
    // Typed, because StartWith([]) would start with no value instead of with an empty collection.
    private static readonly IReadOnlyCollection<ReadySpoolModel> None = [];

    /// <summary>
    ///     All foils in the order of the foil view. Sends nothing while the foils are loading or a lost connection is restored,
    ///     because the cache is empty then although the server has foils.
    /// </summary>
    public static IObservable<IReadOnlyList<FoilOption>> Watch(ISpoolManager spoolManager)
        => spoolManager.CurrentSpools.ObserveOnUserInterface()
                       .ToCollection()
                       .StartWith(None)
                       .CombineLatest(spoolManager.Count.ObserveOnUserInterface(), (spools, count) => (Spools: spools, Count: count.Value))
                       .Where(state => state.Spools.Count > 0 || state.Count == 0)
                       .Select(state => Sort(state.Spools));

    private static IReadOnlyList<FoilOption> Sort(IReadOnlyCollection<ReadySpoolModel> spools)
        =>
        [
            .. spools.OrderBy(spool => spool.Category, ReadySpoolSorter.CategorySorter)
                     .ThenBy(spool => spool.Name, ReadySpoolSorter.NameSorter)
                     .Select(spool => new FoilOption(spool.Name, spool.Category)),
        ];
}
