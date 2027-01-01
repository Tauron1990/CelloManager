namespace ColloManager.Services.Logic.Databases;

/// <param name="Usage">Size of all databases together; null before the first measurement and if they cannot be measured.</param>
/// <param name="IsUnreadable">Whether the last measurement failed.</param>
/// <param name="IsCompacting">Whether databases are being compacted, by a user or by the nightly run.</param>
/// <param name="LastCompaction">Result of the last compaction that a user started.</param>
public sealed record DatabaseCareStatus(DatabaseUsage? Usage = null, bool IsUnreadable = false, bool IsCompacting = false, CompactionResult? LastCompaction = null);
