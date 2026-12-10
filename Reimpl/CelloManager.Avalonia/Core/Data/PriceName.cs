using AltaSoft.DomainPrimitives;

namespace CelloManager.Core.Data;

#pragma warning disable MA0097
public sealed partial class PriceName : IDomainValue<string>
#pragma warning restore MA0097
{
    public static PrimitiveValidationResult Validate(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? PrimitiveValidationResult.Error("Name darf nicht Leer sein") : PrimitiveValidationResult.Ok;
    }
    
    public static implicit operator PriceName(SpoolCategory category) => new(category);
}