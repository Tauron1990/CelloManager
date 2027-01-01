using System.Collections.Immutable;
using System.Text.Json.Serialization;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Jobs;

/// <param name="Id">Created by the form, so that a repeated request does not create a second job.</param>
/// <param name="Version">Changes with every change of the job; see <see cref="SaveJobRequest" />.</param>
/// <param name="Name">Number or name.</param>
/// <param name="Customer">Customer, or null.</param>
/// <param name="DueDate">Date of delivery, without a time zone.</param>
/// <param name="Urgency">Urgency of the whole job.</param>
/// <param name="Parts">The parts in the order of the input.</param>
/// <param name="Completed">Time in UTC at which the last part was completed; null while the job is open. Only the server sets it.</param>
public sealed record Job(
    EntityId Id,
    EntityId Version,
    string Name,
    string? Customer,
    [property: JsonRequired] DateOnly DueDate,
    [property: JsonRequired] JobUrgency Urgency,
    ImmutableList<JobPart> Parts,
    DateTimeOffset? Completed = null) : IHasId
{
    [JsonIgnore]
    public bool IsOpen => Completed is null;

    /// <summary>False if properties are missing in the JSON, which are null or uninitialized then in spite of their type.</summary>
    public bool IsComplete()
        => Id.IsInitialized()
        && Version.IsInitialized()
        && Name is not null
        && Parts is not null
        && Parts.TrueForAll(part => part is not null && part.Id.IsInitialized() && part.FoilName is not null && part.FoilCategory is not null && part.Finishing.IsComplete());

    /// <summary>Removes surrounding spaces and turns empty optional texts into null.</summary>
    public Job Normalize()
        => this with
        {
            Name = Name.Trim(),
            Customer = JobRules.Normalize(Customer),
            Parts = Parts.ConvertAll(part => part with { Label = JobRules.Normalize(part.Label), Finishing = part.Finishing.Normalize() }),
        };

    /// <summary>Returns the reason for the user why the input must not be used, or null if it is valid. It never contains the input.</summary>
    public string? FindProblem()
        => JobRules.CheckName(Name)
        ?? JobRules.CheckCustomer(Customer)
        ?? (Enum.IsDefined(Urgency) ? null : "Die Dringlichkeit ist unbekannt.")
        ?? JobRules.CheckParts(Parts);
}
