using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Jobs;

/// <summary>Stores the types of finishing that can be selected for the parts of a job. The entries are never logged.</summary>
public sealed class JobFinishingStore(OptionsRepository options, ILogger<JobFinishingStore> logger)
{
    /// <summary>The key of the stored setting; changing it loses it.</summary>
    public const string OptionKey = "JobFinishing";

    /// <summary>Starts with the stored list, which is empty while nothing valid is stored.</summary>
    public IObservable<FinishingList> Finishing => options.Watch(OptionKey).Select(Read).DistinctUntilChanged();

    public async Task Save(FinishingList list)
    {
        await options.AddOrUpdate(OptionKey, list, SerializerContext.Instance.FinishingList).ConfigureAwait(false);
        logger.LogInformation(new EventId(16008, "JobFinishingSaved"), "The list of the types of finishing was saved with {Count} entries", list.Entries.Count);
    }

    // An error must not leave the stream, because it would end the event connection of the browser.
    private FinishingList Read(Optional<OptionEntry> entry)
    {
        if(!entry.HasValue)
        {
            return FinishingList.Empty;
        }

        try
        {
            if(entry.Value.Deserialize(SerializerContext.Instance.FinishingList) is { } list && list.IsComplete() && list.FindProblem() is null)
            {
                return list;
            }

            logger.LogWarning(new EventId(16009, "JobFinishingUnusable"), "The stored types of finishing are invalid; the list is empty until a new one is saved");
        }
        catch (Exception error)
        {
            // The exception is not logged, because its text can quote the stored entries.
            logger.LogWarning(new EventId(16009, "JobFinishingUnusable"), "The stored types of finishing are unreadable ({ErrorType}); the list is empty until a new one is saved", error.GetType().Name);
        }

        return FinishingList.Empty;
    }
}
