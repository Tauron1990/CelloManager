using Vogen;

namespace ColloManager.Services.Data;

[ValueObject<int>]
[Instance("NotSet", -1)]
public readonly partial struct SpoolAmount 
{
    /// <summary>The highest stock that adding single spools may reach. Imports and deliveries may exceed it.</summary>
    public const int MaxStock = 1000;

    public bool CanIncrement => Value is >= 0 and < MaxStock;

    public bool CanDecrement => Value > 0;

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
        return input > short.MaxValue ? short.MaxValue : input;
    }
    private static Validation Validate(int input)
    {
        bool isValid = input is >= 0 and < short.MaxValue;
        return isValid ? Validation.Ok : Validation.Invalid("Der wert muss Über/gleich 0 und Kleiner als 32000 sein");
    }
}