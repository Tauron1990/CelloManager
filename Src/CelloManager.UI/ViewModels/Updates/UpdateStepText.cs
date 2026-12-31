using ColloManager.Services.Logic.Updates;

namespace CelloManager.UI.ViewModels.Updates;

internal static class UpdateStepText
{
    /// <summary>Describes the running step; null if no installation is running.</summary>
    public static string? Describe(UpdateStatus status)
        => status.Step switch
        {
            UpdateStep.Downloading => $"Version {status.Available?.Version} wird heruntergeladen ({status.Progress} %).",
            UpdateStep.Verifying => "Der Download wird geprüft.",
            UpdateStep.Extracting => "Die neue Version wird entpackt.",
            UpdateStep.Restarting => "CelloManager wird neu gestartet und ist gleich wieder erreichbar.",
            _ => null,
        };
}
