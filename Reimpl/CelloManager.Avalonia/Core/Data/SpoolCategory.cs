using AltaSoft.DomainPrimitives;

namespace CelloManager.Core.Data;

#pragma warning disable MA0097
public sealed partial class SpoolCategory : IDomainValue<string>
#pragma warning restore MA0097
{
    public static PrimitiveValidationResult Validate(string value) 
        => string.IsNullOrWhiteSpace(value) ? PrimitiveValidationResult.Error("Rollen Kategory darf nicht leer sein") : PrimitiveValidationResult.Ok;
}