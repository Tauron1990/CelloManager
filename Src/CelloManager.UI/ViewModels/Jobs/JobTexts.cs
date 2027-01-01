using System.Globalization;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>The texts and formats of the jobs.</summary>
public static class JobTexts
{
    private const string FieldFormat = "yyyy-MM-dd";

    public const string CompletedMessage = "Der Auftrag ist fertig und steht jetzt unter „Abgeschlossen“.";

    public const string NotFoundMessage = "Diesen Auftrag oder dieses Teil gibt es nicht mehr.";

    public static string GetName(JobUrgency urgency)
        => urgency switch
        {
            JobUrgency.Rush => "Eilig",
            JobUrgency.Urgent => "Dringend",
            _ => "Normal",
        };

    public static string Format(DateOnly date) => date.ToString("dd.MM.yyyy", GermanCulture.Culture);

    public static string Format(int number) => number.ToString("N0", GermanCulture.Culture);

    public static string FormatSize(JobPart part)
        => $"{part.Width.ToString("0.#", GermanCulture.Culture)} × {part.Length.ToString("0.#", GermanCulture.Culture)} cm";

    public static string GetFoil(SpoolName name, SpoolCategory category) => $"{name.Value} {category.Value}";

    /// <summary>The value of a date field, which is independent of the culture.</summary>
    public static string ToField(DateOnly date) => date.ToString(FieldFormat, CultureInfo.InvariantCulture);

    public static DateOnly? FromField(string? value)
        => DateOnly.TryParseExact(value, FieldFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date) ? date : null;

    /// <summary>Why nothing was saved.</summary>
    public static string GetRejection(JobResult result)
        => result.Outcome switch
        {
            JobOutcome.NotFound => "Diesen Auftrag gibt es nicht mehr. Die Eingaben wurden nicht gespeichert.",
            JobOutcome.Changed => "Der Auftrag wurde inzwischen geändert. Bitte abbrechen und erneut „Bearbeiten“ wählen.",
            JobOutcome.AlreadyCompleted => "Der Auftrag wurde inzwischen abgeschlossen. Die Eingaben wurden nicht gespeichert.",
            _ => result.Reason ?? "Die Eingaben sind ungültig.",
        };
}
