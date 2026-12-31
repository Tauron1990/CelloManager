using System.Globalization;
using ColloManager.Services.Logic.Foil.ImportFiles;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>An entry of the import explorer, prepared for display.</summary>
public sealed record ImportFileModel(string Path, string Name, ImportEntryKind Kind, string? Details)
{
    private const double KiloByte = 1024;

    public bool IsFolder => Kind == ImportEntryKind.Folder;

    public static ImportFileModel Create(ImportFileEntry entry) => new(entry.Path, entry.Name, entry.Kind, FormatDetails(entry));

    private static string? FormatDetails(ImportFileEntry entry)
    {
        if(entry.Kind == ImportEntryKind.Folder)
        {
            return null;
        }

        string kind = entry.Kind == ImportEntryKind.Json ? "JSON-Datei" : "Alte Datenbank";
        string? modified = entry.Modified?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
        return string.Join(" · ", new[] { modified, kind, FormatSize(entry.Size) }.OfType<string>());
    }

    private static string FormatSize(long size)
        => size switch
        {
            < 1024 => string.Create(CultureInfo.CurrentCulture, $"{size} Byte"),
            < 1024 * 1024 => string.Create(CultureInfo.CurrentCulture, $"{size / KiloByte:0.#} KB"),
            _ => string.Create(CultureInfo.CurrentCulture, $"{size / KiloByte / KiloByte:0.#} MB"),
        };
}
