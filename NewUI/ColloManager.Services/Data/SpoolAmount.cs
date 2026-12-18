using Vogen;

namespace ColloManager.Services.Data;

[ValueObject<int>]
[Instance("NotSet", -1)]
public readonly partial struct SpoolAmount 
{
    public static int To(SpoolAmount? value) => value.GetValueOrDefault(0);

    public static bool operator <(SpoolAmount left, SpoolAmount right)
    {
        return left.CompareTo(right) < 0;
    }

    public static bool operator <=(SpoolAmount left, SpoolAmount right)
    {
        return left.CompareTo(right) <= 0;
    }

    public static bool operator >(SpoolAmount left, SpoolAmount right)
    {
        return left.CompareTo(right) > 0;
    }

    public static bool operator >=(SpoolAmount left, SpoolAmount right)
    {
        return left.CompareTo(right) >= 0;
    }
    private static int NormalizeInput(int input)
    {
        return input > byte.MaxValue ? byte.MaxValue : input;
    }
    private static Validation Validate(int input)
    {
        bool isValid = input is > 0 and < byte.MaxValue;
        return isValid ? Validation.Ok : Validation.Invalid("Der wert muss Über 0 und Kleiner als 255 sein");
    }
}