using EverTask.Abstractions;

namespace CelloManager.Core.Tasks;

/// <summary>Deletes daily whatever has expired. The type name is part of the stored task.</summary>
public sealed record CleanUpExpiredDataTask : IEverTask;
