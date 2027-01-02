using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace ColloManager.Services.Logic.Jobs;

/// <summary>The jobs for laminating printed sheets. Everybody may do everything. Jobs never change the stock.</summary>
public interface IJobManager
{
    /// <summary>The open jobs; sends nothing until they are loaded.</summary>
    IObservable<JobList> Jobs { get; }

    /// <summary>The current retention time, or the default one while nothing valid is stored.</summary>
    IObservable<JobRetention> Retention { get; }

    /// <summary>The types of finishing that can be selected for a part; empty while nothing valid is stored.</summary>
    IObservable<FinishingList> Finishing { get; }

    /// <summary>The surcharge for waste, or the default one while nothing valid is stored.</summary>
    IObservable<ConsumptionSettings> Consumption { get; }

    /// <summary>Stores a new job. Repeating a request changes nothing; see <see cref="SaveJobRequest" />.</summary>
    Task<JobResult> Create(SaveJobRequest request);

    /// <summary>Changes an open job if it is still the one the input is based on. Completed parts must stay as they are.</summary>
    Task<JobResult> Update(SaveJobRequest request);

    /// <summary>Completes a part. Completing it again keeps the first time.</summary>
    Task<JobResult> CompletePart(EntityId job, EntityId part);

    /// <summary>Makes a part open again, and with it the whole job.</summary>
    Task<JobResult> ReopenPart(EntityId job, EntityId part);

    /// <summary>Deletes an open or completed job. Returns false if it does not exist.</summary>
    Task<bool> Delete(EntityId job);

    /// <summary>Returns the given number of jobs that were completed last.</summary>
    Task<CompletedJobs> GetCompleted(int count);

    /// <summary>Returns the reason if the value is invalid.</summary>
    Task<ErrorMessage?> SaveRetention(JobRetention retention);

    /// <summary>Replaces the types of finishing. Parts that are already stored keep their texts. Returns the reason if the list is invalid.</summary>
    Task<ErrorMessage?> SaveFinishing(FinishingList list);

    /// <summary>Returns the reason if the value is invalid.</summary>
    Task<ErrorMessage?> SaveConsumption(ConsumptionSettings settings);

    /// <summary>Counts the jobs that would expire with the given retention time, but not with the stored one.</summary>
    Task<int> CountExpiring(JobRetention retention);
}
