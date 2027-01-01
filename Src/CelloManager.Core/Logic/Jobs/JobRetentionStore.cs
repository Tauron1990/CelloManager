using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Jobs;

/// <summary>Stores how long completed jobs are kept.</summary>
public sealed class JobRetentionStore(OptionsRepository options, ILogger<JobRetentionStore> logger)
{
    /// <summary>The key of the stored setting; changing it loses it.</summary>
    public const string OptionKey = "JobRetention";

    public IObservable<JobRetention> Retention => options.Watch(OptionKey).Select(entry => Read(entry) ?? JobRetention.Default).DistinctUntilChanged();

    /// <summary>Returns null if the stored value is unusable. Nothing may be deleted then, because the real value could be longer than the default.</summary>
    public async Task<JobRetention?> GetStored() => Read(await options.Watch(OptionKey).FirstAsync());

    public async Task Save(JobRetention retention)
    {
        await options.AddOrUpdate(OptionKey, retention, SerializerContext.Instance.JobRetention).ConfigureAwait(false);
        logger.LogInformation(new EventId(16005, "JobRetentionSaved"), "Completed jobs are kept for {Months} months", retention.Months);
    }

    // An error must not leave the stream, because it would end the event connection of the browser.
    private JobRetention? Read(Optional<OptionEntry> entry)
    {
        if(!entry.HasValue)
        {
            return JobRetention.Default;
        }

        try
        {
            if(entry.Value.Deserialize(SerializerContext.Instance.JobRetention) is { } retention && retention.FindProblem() is null)
            {
                return retention;
            }

            logger.LogWarning(new EventId(16006, "JobRetentionUnusable"), "The stored retention time of jobs is invalid; nothing is deleted until a new one is saved");
        }
        catch (Exception error)
        {
            logger.LogWarning(new EventId(16006, "JobRetentionUnusable"), error, "The stored retention time of jobs is unreadable; nothing is deleted until a new one is saved");
        }

        return null;
    }
}
