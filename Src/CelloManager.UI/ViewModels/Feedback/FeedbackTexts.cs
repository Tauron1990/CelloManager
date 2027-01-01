using System.Collections.Immutable;
using System.Globalization;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Logging;

namespace CelloManager.UI.ViewModels.Feedback;

/// <summary>The texts that more than one view of the feedback shows.</summary>
public static class FeedbackTexts
{
    public const string ForbiddenMessage = "Das ist nur an dem PC möglich, auf dem der Server läuft.";

    public const string MissingMessage = "Diese Rückmeldung gibt es nicht mehr. Sie wurde inzwischen gelöscht.";

    public static string GetName(FeedbackKind kind) => kind == FeedbackKind.Wish ? "Wunsch" : "Fehler";

    public static string GetName(FeedbackState state)
        => state switch
        {
            FeedbackState.New => "Neu",
            FeedbackState.Accepted => "Angenommen",
            FeedbackState.Done => "Erledigt",
            FeedbackState.Rejected => "Abgelehnt",
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown state of feedback."),
        };

    /// <summary>Returns why nothing can be changed here, or null if this needs no explanation.</summary>
    public static string? GetHint(FeedbackAccess access)
        => access switch
        {
            FeedbackAccess.Proxy => "Der Zugriff läuft über einen Proxy. Deshalb lassen sich Rückmeldungen hier nur lesen und abschicken, aber nicht bearbeiten.",
            FeedbackAccess.Container => "Der Server läuft in einem Container. Deshalb lassen sich Rückmeldungen nur lesen und abschicken, aber nicht bearbeiten.",
            _ => null,
        };

    public static string FormatTime(DateTimeOffset time, TimeZoneInfo timeZone)
        => TimeZoneInfo.ConvertTime(time, timeZone).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Formats the messages; the day is only named if it differs from the one of the feedback.</summary>
    public static ImmutableList<string> FormatMessages(FeedbackContext context, DateTimeOffset feedbackTime, TimeZoneInfo timeZone)
    {
        DateTime day = TimeZoneInfo.ConvertTime(feedbackTime, timeZone).Date;
        return [.. context.Messages.Select(message => FormatMessage(message, day, timeZone))];
    }

    private static string FormatMessage(FeedbackMessage message, DateTime day, TimeZoneInfo timeZone)
    {
        DateTimeOffset time = TimeZoneInfo.ConvertTime(message.Time, timeZone);
        string timeText = time.ToString(time.Date == day ? "HH:mm" : "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
        string origin = message.IsServer ? "Server" : "Browser";
        string severity = message.Severity == LogSeverity.Warning ? "Warnung" : "Fehler";
        return $"{timeText} {origin}, {severity}: {message.Text}";
    }
}
