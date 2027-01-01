using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CelloManager.Data;

/// <summary>One change of the stock. The entries belong to the foil with the id, even after it was deleted.</summary>
[Index(nameof(SpoolId))]
[Index(nameof(Reverses), IsUnique = true)]
public sealed class StockMovementDb
{
    /// <summary>Assigned by the database in the order of the bookings and never used twice.</summary>
    [Key]
    public long Number { get; init; }

    public DateTimeOffset Time { get; init; }

    [MaxLength(36)]
    public string SpoolId { get; init; } = string.Empty;

    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(100)]
    public string Category { get; init; } = string.Empty;

    public int Kind { get; init; }

    public int Amount { get; init; }

    /// <summary>The stock after the change.</summary>
    public int Stock { get; init; }

    /// <summary>The number of the booking that this one takes back. A booking can be taken back only once.</summary>
    public long? Reverses { get; init; }
}
