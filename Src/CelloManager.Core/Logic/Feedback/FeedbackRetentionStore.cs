using CelloManager.Core.Data;
using ColloManager.Services.Logic.Feedback;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Feedback;

/// <summary>Stores how long closed feedback is kept.</summary>
#pragma warning disable CS9113 // Used by the implementation.
public sealed class FeedbackRetentionStore(OptionsRepository options, ILogger<FeedbackRetentionStore> logger)
#pragma warning restore CS9113
{
    /// <summary>The key of the stored setting; changing it loses it.</summary>
    public const string OptionKey = "FeedbackRetention";

    public IObservable<FeedbackRetention> Retention => throw new NotImplementedException();

    /// <summary>Returns null if the stored value is unusable. Nothing may be deleted then, because the real value could be longer than the default.</summary>
    public Task<FeedbackRetention?> GetStored() => throw new NotImplementedException();

    public Task Save(FeedbackRetention retention) => throw new NotImplementedException();
}
