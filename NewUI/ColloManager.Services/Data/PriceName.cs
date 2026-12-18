using Vogen;

namespace ColloManager.Services.Data;

[ValueObject<string>]
public sealed partial class PriceName
{
    public static implicit operator PriceName(SpoolCategory category) => From(category);

    public static bool operator <(PriceName left, PriceName right)
    {
        return ReferenceEquals(left, null) ? !ReferenceEquals(right, null) : left.CompareTo(right) < 0;
    }

    public static bool operator <=(PriceName left, PriceName right)
    {
        return ReferenceEquals(left, null) || left.CompareTo(right) <= 0;
    }

    public static bool operator >(PriceName left, PriceName right)
    {
        return !ReferenceEquals(left, null) && left.CompareTo(right) > 0;
    }

    public static bool operator >=(PriceName left, PriceName right)
    {
        return ReferenceEquals(left, null) ? ReferenceEquals(right, null) : left.CompareTo(right) >= 0;
    }
    private static string NormalizeInput(string input)
    {
        return input.AsSpan().FilterChar(char.IsLetterOrDigit);
    }
    private static Validation Validate(string input)
    {
        bool isValid = !string.IsNullOrEmpty(input);
        return isValid ? Validation.Ok : Validation.Invalid("Preis Name darf nicht Leer sein");
    }
}