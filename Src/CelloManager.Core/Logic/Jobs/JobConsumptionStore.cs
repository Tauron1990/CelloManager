using CelloManager.Core.Data;
using ColloManager.Services.Logic.Jobs;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Jobs;

/// <summary>Stores the surcharge for waste that is added to the consumption of all jobs.</summary>
#pragma warning disable CS9113
public sealed class JobConsumptionStore(OptionsRepository options, ILogger<JobConsumptionStore> logger)
#pragma warning restore CS9113
{
    /// <summary>The key of the stored setting; changing it loses it.</summary>
    public const string OptionKey = "JobConsumption";

    /// <summary>Starts with the stored surcharge, which is the default one while nothing valid is stored.</summary>
    public IObservable<ConsumptionSettings> Consumption => throw new NotImplementedException();

    public Task Save(ConsumptionSettings settings) => throw new NotImplementedException();
}
