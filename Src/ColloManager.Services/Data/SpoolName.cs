using Vogen;

namespace ColloManager.Services.Data;

#pragma warning disable MA0097

[ValueObject<string>]
[Instance("Empty", "")]
public sealed partial class SpoolName
{
    private static Validation Validate(string value)
    {
        if(string.IsNullOrEmpty(value))
        {
            return Validation.Invalid("Der Rollen Name darf nicht Leer sein");
        }

        return !char.IsDigit(value[0])
            ? Validation.Invalid("Rollen Name muss mit einer Zahl beginnen")
            : Validation.Ok;
    }

    private static string NormalizeInput(string input)
    {
        return input.AsSpan().FilterChar(c => char.IsLetterOrDigit(c) || c == ',' || c == ' ');
    }
}