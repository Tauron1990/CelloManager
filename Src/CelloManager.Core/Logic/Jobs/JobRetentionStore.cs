using CelloManager.Core.Data;
using ColloManager.Services.Logic.Jobs;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Jobs;

/// <summary>Stores how long completed jobs are kept.</summary>
#pragma warning disable CS9113 // Used by the implementation
public sealed class JobRetentionStore(OptionsRepository options, ILogger<JobRetentionStore> logger)
#pragma warning restore CS9113
{
    /// <summary>The key of the stored setting; changing it loses it.</summary>
    public const string OptionKey = "JobRetention";

    public IObservable<JobRetention> Retention => throw new NotImplementedException();

    /// <summary>Returns null if the stored value is unusable. Nothing may be deleted then, because the real value could be longer than the default.</summary>
    public Task<JobRetention?> GetStored() => throw new NotImplementedException();

    public Task Save(JobRetention retention) => throw new NotImplementedException();
}
