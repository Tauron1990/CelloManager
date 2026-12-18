using Vogen;

namespace ColloManager.Services.Data;

[ValueObject<string>]
[Instance("Empty", "")]
public sealed partial class SpoolCategory
{
    public static bool operator <(SpoolCategory left, SpoolCategory right)
    {
        return ReferenceEquals(left, null) ? !ReferenceEquals(right, null) : left.CompareTo(right) < 0;
    }

    public static bool operator <=(SpoolCategory left, SpoolCategory right)
    {
        return ReferenceEquals(left, null) || left.CompareTo(right) <= 0;
    }

    public static bool operator >(SpoolCategory left, SpoolCategory right)
    {
        return !ReferenceEquals(left, null) && left.CompareTo(right) > 0;
    }

    public static bool operator >=(SpoolCategory left, SpoolCategory right)
    {
        return ReferenceEquals(left, null) ? ReferenceEquals(right, null) : left.CompareTo(right) >= 0;
    }
    private static string NormalizeInput(string input)
    {
        ReadOnlySpan<char> data = input;
        return data.FilterChar(char.IsLetterOrDigit);
    }

    private static Validation Validate(string input)
    {
        bool isValid = !string.IsNullOrEmpty(input);
        return isValid ? Validation.Ok : Validation.Invalid("Kategoie darf nicht Leer sein");
    }
}