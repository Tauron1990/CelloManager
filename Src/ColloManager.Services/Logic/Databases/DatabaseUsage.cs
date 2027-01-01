namespace ColloManager.Services.Logic.Databases;

/// <param name="Size">Size in bytes.</param>
/// <param name="Free">Empty space within the size in bytes. Compacting usually gains a little more.</param>
public sealed record DatabaseUsage(long Size, long Free);
