using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace CelloManager.Core.Logic.Foil;

/// <summary>Reads and validates all records of a JSON import before anything is stored.</summary>
internal static class JsonImportReader
{
    public static bool TryRead(JsonElement root, out SpoolData[] spools, [NotNullWhen(false)] out ErrorMessage? error)
    {
        spools = [];
        error = null;
        if(root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0)
        {
            error = CreateError("Die Datei enthält keine Liste mit Datensätzen");
            return false;
        }

        List<SpoolData> records = [];
        foreach (JsonElement entry in root.EnumerateArray())
        {
            if(!TryReadRecord(entry, out SpoolData? spool, out string? problem))
            {
                error = CreateError($"Datensatz {records.Count + 1}: {problem}");
                return false;
            }

            records.Add(spool);
        }

        spools = [.. records];
        return true;
    }

    private static bool TryReadRecord(JsonElement entry, [NotNullWhen(true)] out SpoolData? spool, [NotNullWhen(false)] out string? problem)
    {
        spool = null;
        if(entry.ValueKind != JsonValueKind.Object)
        {
            problem = "Der Eintrag ist kein Objekt";
            return false;
        }

        if(!TryReadText(entry, "Name", out string? name, out problem)
        || !TryReadText(entry, "Category", out string? category, out problem)
        || !TryReadAmount(entry, "Amount", out SpoolAmount amount, out problem)
        || !TryReadAmount(entry, "NeedAmount", out SpoolAmount needAmount, out problem))
        {
            return false;
        }

        spool = SpoolData.New(name, category, amount, needAmount);
        return true;
    }

    private static bool TryReadText(JsonElement entry, string field, [NotNullWhen(true)] out string? text, [NotNullWhen(false)] out string? problem)
    {
        JsonElement value = FindField(entry, field);
        text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        problem = string.IsNullOrWhiteSpace(text) ? $"{field} fehlt oder ist leer" : null;
        return problem is null;
    }

    // The implicit cast from int to SpoolAmount does not validate, so the range is checked explicitly.
    private static bool TryReadAmount(JsonElement entry, string field, out SpoolAmount amount, [NotNullWhen(false)] out string? problem)
    {
        problem = null;
        amount = SpoolAmount.NotSet;
        JsonElement value = FindField(entry, field);
        if(value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number)
                                                   && (number == SpoolAmount.NotSet.Value || SpoolAmount.TryFrom(number, out amount)))
        {
            return true;
        }

        problem = $"{field} fehlt oder ist keine ganze Zahl von -1 bis {short.MaxValue - 1}";
        return false;
    }

    // Returns an element of kind Undefined if the field is missing.
    private static JsonElement FindField(JsonElement entry, string field)
        => entry.EnumerateObject().LastOrDefault(property => string.Equals(property.Name, field, StringComparison.OrdinalIgnoreCase)).Value;

    private static ErrorMessage CreateError(string problem) => new("Import", $"{problem}. Es wurde nichts importiert.");
}