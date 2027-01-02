using System.Reactive.Linq;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Jobs;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>What the consumption of every part is calculated from, apart from the part itself.</summary>
public sealed record JobConsumptionBasis(ConsumptionSettings Settings, RollLengthList RollLengths)
{
    /// <summary>
    ///     Starts with null, because the surcharge is not known yet and a consumption without it would be too low. Until the
    ///     lengths are known, they count as empty.
    /// </summary>
    public static IObservable<JobConsumptionBasis?> Watch(IJobManager jobManager, ISpoolPriceManager spoolPriceManager)
        => jobManager.Consumption.ObserveOnUserInterface()
                     .CombineLatest(
                          spoolPriceManager.RollLengths.ObserveOnUserInterface().StartWith(RollLengthList.Empty),
                          (settings, rollLengths) => (JobConsumptionBasis?)new JobConsumptionBasis(settings, rollLengths))
                     .StartWith((JobConsumptionBasis?)null);

    public string GetText(JobPart part) => JobTexts.Format(JobConsumption.Calculate(part, Settings, RollLengths));
}
