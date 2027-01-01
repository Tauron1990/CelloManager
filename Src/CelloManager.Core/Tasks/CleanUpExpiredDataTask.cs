using EverTask.Abstractions;

namespace CelloManager.Core.Tasks;

/// <summary>Deletes daily whatever has expired and then takes care of the databases. The type name is part of the stored task.</summary>
public sealed record CleanUpExpiredDataTask : IEverTask;
