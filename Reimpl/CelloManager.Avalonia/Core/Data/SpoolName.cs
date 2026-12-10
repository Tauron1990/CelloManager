using AltaSoft.DomainPrimitives;

namespace CelloManager.Core.Data;

#pragma warning disable MA0097

public sealed partial class SpoolName : IDomainValue<string>
{
    public static PrimitiveValidationResult Validate(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return PrimitiveValidationResult.Error("Der Rollen Name darf nicht Leer sein");
        }

        return !char.IsDigit(value[0]) 
            ? PrimitiveValidationResult.Error("Rollen Name muss mit einer Zahl beginnen") : PrimitiveValidationResult.Ok;
    }
}