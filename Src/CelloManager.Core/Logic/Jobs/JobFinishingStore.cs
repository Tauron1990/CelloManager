using CelloManager.Core.Data;
using ColloManager.Services.Logic.Jobs;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Jobs;

/// <summary>Stores the types of finishing that can be selected for the parts of a job. The entries are never logged.</summary>
#pragma warning disable CS9113
public sealed class JobFinishingStore(OptionsRepository options, ILogger<JobFinishingStore> logger)
#pragma warning restore CS9113
{
    /// <summary>The key of the stored setting; changing it loses it.</summary>
    public const string OptionKey = "JobFinishing";

    /// <summary>Starts with the stored list, which is empty while nothing valid is stored.</summary>
    public IObservable<FinishingList> Finishing => throw new NotImplementedException();

    public Task Save(FinishingList list) => throw new NotImplementedException();
}
