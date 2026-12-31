using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace CelloManager.Core.Logic.Foil;

/// <summary>Reads and validates all records of a JSON import before anything is stored.</summary>
internal static class JsonImportReader
{
    /// <summary>Value of <see cref="SpoolPrice.NotSet" /> and <see cref="SpoolLenght.NotSet" /> in the file.</summary>
    private const double Unset = -1;

    private delegate bool RecordReader<TRecord>(JsonElement entry, [NotNullWhen(true)] out TRecord? record, [NotNullWhen(false)] out string? problem);

    /// <summary>Accepts an object with the sections Spools and Prices, or a plain list of spools from older exports.</summary>
    public static bool TryRead(JsonElement root, [NotNullWhen(true)] out InventoryData? data, [NotNullWhen(false)] out ErrorMessage? error)
    {
        data = null;
        bool isObject = root.ValueKind == JsonValueKind.Object;
        JsonElement spoolList = isObject ? FindField(root, nameof(InventoryData.Spools)) : root;
        JsonElement priceList = isObject ? FindField(root, nameof(InventoryData.Prices)) : default;

        if(!TryReadList(spoolList, "Datensatz", TryReadSpool, out SpoolData[] spools, out error)
        || !TryReadList(priceList, "Preis", TryReadPrice, out PriceDefinition[] prices, out error))
        {
            return false;
        }

        if(spools.Length + prices.Length == 0)
        {
            error = NoRecords();
            return false;
        }

        data = new InventoryData(spools, prices);
        return true;
    }

    // A missing section is empty; the caller checks that there is at least one record.
    private static bool TryReadList<TRecord>(JsonElement list, string label, RecordReader<TRecord> read, out TRecord[] records, [NotNullWhen(false)] out ErrorMessage? error)
    {
        records = [];
        error = null;
        if(list.ValueKind == JsonValueKind.Undefined)
        {
            return true;
        }

        if(list.ValueKind != JsonValueKind.Array)
        {
            error = NoRecords();
            return false;
        }

        List<TRecord> found = [];
        foreach (JsonElement entry in list.EnumerateArray())
        {
            if(!read(entry, out TRecord? record, out string? problem))
            {
                error = CreateError($"{label} {found.Count + 1}: {problem}");
                return false;
            }

            found.Add(record);
        }

        records = [.. found];
        return true;
    }

    private static bool TryReadPrice(JsonElement entry, [NotNullWhen(true)] out PriceDefinition? definition, [NotNullWhen(false)] out string? problem)
    {
        definition = null;
        if(entry.ValueKind != JsonValueKind.Object)
        {
            problem = "Der Eintrag ist kein Objekt";
            return false;
        }

        if(!TryReadText(entry, "Name", out string? text, out problem))
        {
            return false;
        }

        if(!PriceName.TryFrom(text, out PriceName? name))
        {
            problem = "Name enthält keine Buchstaben oder Ziffern";
            return false;
        }

        if(!TryReadNumber(entry, "Price", out double number) || !TryCreatePrice(number, out SpoolPrice price))
        {
            problem = $"Price fehlt oder ist keine Zahl von 0 bis unter {int.MaxValue}";
            return false;
        }

        if(!TryReadNumber(entry, "Lenght", out number) || !TryCreateLenght(number, out SpoolLenght lenght))
        {
            problem = $"Lenght fehlt oder ist keine Zahl über 0 und unter {short.MaxValue}";
            return false;
        }

        definition = PriceDefinition.New(name, price, lenght);
        return true;
    }

    // Unset values are part of an export and must therefore be accepted.
    private static bool TryCreatePrice(double number, out SpoolPrice price)
    {
        price = SpoolPrice.NotSet;
        return number is Unset || SpoolPrice.TryFrom(number, out price);
    }

    private static bool TryCreateLenght(double number, out SpoolLenght lenght)
    {
        lenght = SpoolLenght.NotSet;
        return number is Unset || SpoolLenght.TryFrom(number, out lenght);
    }

    private static bool TryReadNumber(JsonElement entry, string field, out double number)
    {
        number = 0;
        JsonElement value = FindField(entry, field);
        return value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out number);
    }

    private static bool TryReadSpool(JsonElement entry, [NotNullWhen(true)] out SpoolData? spool, [NotNullWhen(false)] out string? problem)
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

        if(!SpoolName.TryFrom(name, out SpoolName? spoolName))
        {
            problem = "Name muss mit einer Ziffer beginnen";
            return false;
        }

        if(!SpoolCategory.TryFrom(category, out SpoolCategory? spoolCategory))
        {
            problem = "Category enthält keine Buchstaben oder Ziffern";
            return false;
        }

        spool = SpoolData.New(spoolName, spoolCategory, amount, needAmount);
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

    private static ErrorMessage NoRecords() => CreateError("Die Daten enthalten keine Liste mit Datensätzen");

    public static ErrorMessage CreateError(string problem) => new("Import", $"{problem}. Es wurde nichts importiert.");
}