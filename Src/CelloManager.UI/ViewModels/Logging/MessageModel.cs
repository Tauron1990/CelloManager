using System.Globalization;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Logging;

namespace CelloManager.UI.ViewModels.Logging;

public sealed record MessageModel(EntityId Id, DateTimeOffset Time, string TimeText, bool IsWarning, string Origin, string Source, string Message)
{
    public const string ServerOrigin = "Server";

    public string Kind => IsWarning ? "Warnung" : "Fehler";

    public static MessageModel Create(LogEntry entry, string origin)
        => new(
            entry.Id,
            entry.Time,
            entry.Time.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture),
            entry.Severity == LogSeverity.Warning,
            origin,
            entry.Source,
            entry.Message);
}
