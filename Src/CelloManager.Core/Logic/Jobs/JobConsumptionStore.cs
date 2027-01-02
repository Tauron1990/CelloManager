using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Jobs;

/// <summary>Stores the surcharge for waste that is added to the consumption of all jobs.</summary>
public sealed class JobConsumptionStore(OptionsRepository options, ILogger<JobConsumptionStore> logger)
{
    /// <summary>The key of the stored setting; changing it loses it.</summary>
    public const string OptionKey = "JobConsumption";

    /// <summary>Starts with the stored surcharge, which is the default one while nothing valid is stored.</summary>
    public IObservable<ConsumptionSettings> Consumption => options.Watch(OptionKey).Select(Read).DistinctUntilChanged();

    public async Task Save(ConsumptionSettings settings)
    {
        await options.AddOrUpdate(OptionKey, settings, SerializerContext.Instance.ConsumptionSettings).ConfigureAwait(false);
        logger.LogInformation(new EventId(16010, "JobConsumptionSaved"), "The surcharge for waste was set to {WastePercent} percent", settings.WastePercent);
    }

    // An error must not leave the stream, because it would end the event connection of the browser.
    private ConsumptionSettings Read(Optional<OptionEntry> entry)
    {
        if(!entry.HasValue)
        {
            return ConsumptionSettings.Default;
        }

        try
        {
            if(entry.Value.Deserialize(SerializerContext.Instance.ConsumptionSettings) is { } settings && settings.FindProblem() is null)
            {
                return settings;
            }

            logger.LogWarning(new EventId(16011, "JobConsumptionUnusable"), "The stored surcharge for waste is invalid; it counts as 0 until a new one is saved");
        }
        catch (Exception error)
        {
            logger.LogWarning(new EventId(16011, "JobConsumptionUnusable"), error, "The stored surcharge for waste is unreadable; it counts as 0 until a new one is saved");
        }

        return ConsumptionSettings.Default;
    }
}
