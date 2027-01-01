using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Feedback;

/// <summary>Stores how long closed feedback is kept.</summary>
public sealed class FeedbackRetentionStore(OptionsRepository options, ILogger<FeedbackRetentionStore> logger)
{
    /// <summary>The key of the stored setting; changing it loses it.</summary>
    public const string OptionKey = "FeedbackRetention";

    public IObservable<FeedbackRetention> Retention => options.Watch(OptionKey).Select(entry => Read(entry) ?? FeedbackRetention.Default).DistinctUntilChanged();

    /// <summary>Returns null if the stored value is unusable. Nothing may be deleted then, because the real value could be longer than the default.</summary>
    public async Task<FeedbackRetention?> GetStored() => Read(await options.Watch(OptionKey).FirstAsync());

    public async Task Save(FeedbackRetention retention)
    {
        await options.AddOrUpdate(OptionKey, retention, SerializerContext.Instance.FeedbackRetention).ConfigureAwait(false);
        logger.LogInformation(new EventId(13006, "FeedbackRetentionSaved"), "Closed feedback is kept for {Months} months", retention.Months);
    }

    // An error must not leave the stream, because it would end the event connection of the browser.
    private FeedbackRetention? Read(Optional<OptionEntry> entry)
    {
        if(!entry.HasValue)
        {
            return FeedbackRetention.Default;
        }

        try
        {
            if(entry.Value.Deserialize(SerializerContext.Instance.FeedbackRetention) is { } retention && retention.FindProblem() is null)
            {
                return retention;
            }

            logger.LogWarning(new EventId(13007, "FeedbackRetentionUnusable"), "The stored retention time of feedback is invalid; nothing is deleted until a new one is saved");
        }
        catch (Exception error)
        {
            logger.LogWarning(new EventId(13007, "FeedbackRetentionUnusable"), error, "The stored retention time of feedback is unreadable; nothing is deleted until a new one is saved");
        }

        return null;
    }
}
