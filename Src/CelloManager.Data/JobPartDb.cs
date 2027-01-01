using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CelloManager.Data;

/// <summary>One part of a job. The id is unique only within the job, because the browser creates it.</summary>
[PrimaryKey(nameof(JobId), nameof(Id))]
[Index(nameof(SpoolId))]
public sealed class JobPartDb
{
    [MaxLength(36)]
    public string JobId { get; init; } = string.Empty;

    [MaxLength(36)]
    public string Id { get; init; } = string.Empty;

    public int Position { get; init; }

    [MaxLength(50)]
    public string? Label { get; init; }

    /// <summary>Follows from name and category. The foil may have been deleted.</summary>
    [MaxLength(36)]
    public string SpoolId { get; init; } = string.Empty;

    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(100)]
    public string Category { get; init; } = string.Empty;

    public int Sides { get; init; }

    public decimal Width { get; init; }

    public decimal Length { get; init; }

    public int Sheets { get; init; }

    /// <summary>The selected types of finishing, stored as a JSON array.</summary>
    public List<string> Finishing { get; init; } = [];

    /// <summary>Null while the part is open.</summary>
    public DateTimeOffset? Completed { get; set; }
}
