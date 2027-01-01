namespace ColloManager.Services.Logic.Jobs;

/// <summary>
///     The rules for the input, shared by the form and the server. Each check returns the reason for the user, or null if
///     the value is valid. The reasons never contain the input, because they may be logged.
/// </summary>
public static class JobRules
{
    public const int MaxNameLength = 50;

    public const int MaxCustomerLength = 100;

    public const int MaxLabelLength = 50;

    public const int MaxParts = 20;

    public const int MinSize = 1;

    public const int MaxSize = 200;

    public const int MaxSheets = 1_000_000;

    /// <summary>Number of completed jobs that are shown at first and added each time.</summary>
    public const int PageSize = 50;

    public static string? CheckName(string? name)
        => string.IsNullOrWhiteSpace(name) ? "Bitte eine Nummer oder einen Namen eingeben." : CheckLength(name, MaxNameLength);

    public static string? CheckCustomer(string? customer) => CheckLength(customer, MaxCustomerLength);

    public static string? CheckLabel(string? label) => CheckLength(label, MaxLabelLength);

    public static string? CheckFinishing(string? entry) => CheckLength(entry, FinishingList.MaxEntryLength);

    /// <summary>Checks the width or length of a sheet in centimeters.</summary>
    public static string? CheckSize(decimal size)
    {
        if(size is < MinSize or > MaxSize)
        {
            return $"Der Wert muss zwischen {MinSize} und {MaxSize} liegen.";
        }

        return decimal.Round(size, 1) == size ? null : "Es ist höchstens eine Nachkommastelle erlaubt.";
    }

    public static string? CheckSheets(int sheets)
        => sheets is >= 1 and <= MaxSheets ? null : $"Der Wert muss zwischen 1 und {MaxSheets.ToString("N0", GermanCulture.Culture)} liegen.";

    public static string? CheckParts(IReadOnlyCollection<JobPart> parts)
    {
        if(parts.Count is < 1 or > MaxParts)
        {
            return $"Ein Auftrag hat 1 bis {MaxParts} Teile.";
        }

        return parts.Select(part => part.Id).Distinct().Count() == parts.Count
            ? parts.Select(CheckPart).FirstOrDefault(problem => problem is not null)
            : "Ein Teil ist doppelt vorhanden.";
    }

    /// <summary>Removes surrounding spaces; an empty text becomes null.</summary>
    public static string? Normalize(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // The empty foil names pass the validation of their types, so they are checked here.
    private static string? CheckPart(JobPart part)
        => CheckLabel(part.Label)
        ?? (part.FoilName.Value.Length == 0 || part.FoilCategory.Value.Length == 0 ? "Bitte eine Folie wählen." : null)
        ?? (part.Sides is 1 or 2 ? null : "Es werden eine oder zwei Seiten kaschiert.")
        ?? CheckSize(part.Width)
        ?? CheckSize(part.Length)
        ?? CheckSheets(part.Sheets)
        ?? part.Finishing.FindSelectionProblem();

    private static string? CheckLength(string? text, int limit)
        => text is null || text.Trim().Length <= limit ? null : $"Es sind höchstens {limit.ToString("N0", GermanCulture.Culture)} Zeichen erlaubt.";
}
