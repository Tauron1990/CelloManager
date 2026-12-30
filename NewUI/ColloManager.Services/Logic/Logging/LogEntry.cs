using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Logging;

/// <param name="Id">Identifies the entry.</param>
/// <param name="Time">Time of the entry in UTC.</param>
/// <param name="Severity">Kind of the entry.</param>
/// <param name="Source">Area that reported the entry.</param>
/// <param name="Message">Text for the user, without a stack trace.</param>
public sealed record LogEntry(EntityId Id, DateTimeOffset Time, LogSeverity Severity, string Source, string Message) : IHasId;
