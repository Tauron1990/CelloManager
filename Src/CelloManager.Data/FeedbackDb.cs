using System.ComponentModel.DataAnnotations;

namespace CelloManager.Data;

/// <summary>One report of an error or a wish.</summary>
public sealed class FeedbackDb
{
    [Key]
    [MaxLength(36)]
    public string Id { get; init; } = string.Empty;

    public int Kind { get; init; }

    [MaxLength(4000)]
    public string Text { get; init; } = string.Empty;

    [MaxLength(50)]
    public string? Name { get; init; }

    public DateTimeOffset Time { get; init; }

    /// <summary>The technical details as JSON.</summary>
    public string Context { get; init; } = string.Empty;

    public int State { get; init; }

    [MaxLength(1000)]
    public string? Answer { get; init; }

    /// <summary>Null while the feedback is open.</summary>
    public DateTimeOffset? Closed { get; init; }
}
