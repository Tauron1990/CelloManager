using Vogen;

namespace ColloManager.Services.Data;

[ValueObject<double>]
[Instance("NotSet", -1)]
public readonly partial struct SpoolPrice
{
    private static double NormalizeInput(double input)
    {
        return input > int.MaxValue ? int.MaxValue : input;
    }
    private static Validation Validate(double input)
    {
        bool isValid = input is >= 0 and < int.MaxValue;
        return isValid ? Validation.Ok : Validation.Invalid($"Der wert muss Über/gleich 0 und Kleiner als {int.MaxValue} sein");
    }

    public static bool operator <(SpoolPrice left, SpoolPrice right)
    {
        return left.CompareTo(right) < 0;
    }

    public static bool operator <=(SpoolPrice left, SpoolPrice right)
    {
        return left.CompareTo(right) <= 0;
    }

    public static bool operator >(SpoolPrice left, SpoolPrice right)
    {
        return left.CompareTo(right) > 0;
    }

    public static bool operator >=(SpoolPrice left, SpoolPrice right)
    {
        return left.CompareTo(right) >= 0;
    }
}