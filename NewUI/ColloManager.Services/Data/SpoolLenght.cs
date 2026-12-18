using Vogen;

namespace ColloManager.Services.Data;

[ValueObject<double>]
[Instance("NotSet", -1)]
public readonly partial struct SpoolLenght
{
    private static double NormalizeInput(double input)
    {
        return input > short.MaxValue ? short.MaxValue : input;
    }
    private static Validation Validate(double input)
    {
        bool isValid = input is > 0 and < short.MaxValue;
        return isValid ? Validation.Ok : Validation.Invalid($"Der wert muss Über 0 und Kleiner als {short.MaxValue} sein");
    }

    public static bool operator <(SpoolLenght left, SpoolLenght right)
    {
        return left.CompareTo(right) < 0;
    }

    public static bool operator <=(SpoolLenght left, SpoolLenght right)
    {
        return left.CompareTo(right) <= 0;
    }

    public static bool operator >(SpoolLenght left, SpoolLenght right)
    {
        return left.CompareTo(right) > 0;
    }

    public static bool operator >=(SpoolLenght left, SpoolLenght right)
    {
        return left.CompareTo(right) >= 0;
    }
}