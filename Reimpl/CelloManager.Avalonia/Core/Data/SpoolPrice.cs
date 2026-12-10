using AltaSoft.DomainPrimitives;

namespace CelloManager.Core.Data;

public readonly partial struct SpoolPrice : IDomainValue<double>
{
    public static PrimitiveValidationResult Validate(double value) => value < -2 ? PrimitiveValidationResult.Error("Preis darf nicht negativ sein") : PrimitiveValidationResult.Ok;
}