using ColloManager.Services.Logic.Log;

namespace ColloManager.Services.Logic.Foil.SpoolManager;

public sealed record ErrorMessage(string Name, string Message, LogSeverity Severity = LogSeverity.Error)
{
    public string FormatForUI() => $"Fehler {Name}: {Message}";
}