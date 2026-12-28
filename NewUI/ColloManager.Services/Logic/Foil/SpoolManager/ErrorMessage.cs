namespace ColloManager.Services.Logic.Foil.SpoolManager;

public sealed record ErrorMessage(string Name, string Message)
{
    public string FormatForUI() => $"Fehler {Name}: {Message}";
}