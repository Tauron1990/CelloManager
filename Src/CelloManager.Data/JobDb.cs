using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace CelloManager.Data;

/// <summary>One job with its parts.</summary>
[Index(nameof(Completed))]
public sealed class JobDb
{
    [Key]
    [MaxLength(36)]
    public string Id { get; init; } = string.Empty;

    /// <summary>Changes with every change of the job or its parts.</summary>
    [MaxLength(36)]
    public string Version { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(100)]
    public string? Customer { get; init; }

    public DateOnly DueDate { get; init; }

    public int Urgency { get; init; }

    /// <summary>UTC ticks, because SQLite cannot sort a DateTimeOffset. Null while the job is open.</summary>
    public long? Completed { get; set; }

    // Without the attribute, a second column would be created, because the name of the key does not follow the convention.
    [ForeignKey(nameof(JobPartDb.JobId))]
    public List<JobPartDb> Parts { get; init; } = [];
}
