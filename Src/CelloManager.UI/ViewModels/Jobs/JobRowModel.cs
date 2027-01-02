using System.Collections.Immutable;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>One part as a row or a card.</summary>
public sealed record JobRowModel(Job Job, JobPart Part, string PartName)
{
    private static readonly StringComparer NameComparer = StringComparer.Create(GermanCulture.Culture, true);

    /// <summary>Ids of parts are unique only within a job.</summary>
    public (EntityId Job, EntityId Part) Key => (Job.Id, Part.Id);

    public bool IsOverdue { get; init; }

    public bool IsFoilMissing { get; init; }

    public string CompletedText { get; init; } = string.Empty;

    public string ConsumptionText { get; private init; } = string.Empty;

    public string UrgencyText => JobTexts.GetName(Job.Urgency);

    public string DueText => JobTexts.Format(Job.DueDate);

    public string Foil => JobTexts.GetFoil(Part.FoilName, Part.FoilCategory);

    public string Sheets => JobTexts.Format(Part.Sheets);

    public string Size => JobTexts.FormatSize(Part);

    public string SidesText => Part.Sides == 1 ? "1 Seite" : $"{Part.Sides} Seiten";

    public string FinishingText => string.Join(", ", Part.Finishing.Entries);

    public string Description => $"{Job.Name}, {PartName}";

    /// <summary>A copy with the consumption of the part, which is empty while the basis is unknown.</summary>
    public JobRowModel WithConsumption(JobConsumptionBasis? basis) => this with { ConsumptionText = basis?.GetText(Part) ?? string.Empty };

    internal static string GetDefaultName(int index) => $"Teil {index + 1}";

    /// <summary>The rows of the open jobs. The foils are null while they are unknown.</summary>
    public static ImmutableList<JobRowModel> CreateOpen(
        IEnumerable<Job> jobs, IReadOnlySet<EntityId>? foils, DateOnly today, JobConsumptionBasis? consumption)
        =>
        [
            .. jobs.OrderByDescending(job => job.Urgency)
                   .ThenBy(job => job.DueDate)
                   .ThenBy(job => job.Name, NameComparer)
                   .ThenBy(job => job.Id.Value)
                   .SelectMany(Create)
                   .Select(row => row with
                                  {
                                      IsOverdue = row.Part.IsOpen && row.Job.DueDate < today,
                                      IsFoilMissing = row.Part.IsOpen && foils is not null && !foils.Contains(row.Part.FoilId),
                                  })
                   .Select(row => row.WithConsumption(consumption)),
        ];

    /// <summary>The rows of the completed jobs, in the order of the server.</summary>
    public static ImmutableList<JobRowModel> CreateCompleted(IEnumerable<Job> jobs, TimeZoneInfo timeZone, JobConsumptionBasis? consumption)
        =>
        [
            .. jobs.SelectMany(Create)
                   .Select(row => row with { CompletedText = FormatDay(row.Part.Completed, timeZone) })
                   .Select(row => row.WithConsumption(consumption)),
        ];

    private static IEnumerable<JobRowModel> Create(Job job)
        => job.Parts.Select((part, index) => new JobRowModel(job, part, part.Label ?? GetDefaultName(index)));

    private static string FormatDay(DateTimeOffset? time, TimeZoneInfo timeZone)
        => time is { } value ? JobTexts.Format(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, timeZone).DateTime)) : string.Empty;
}
