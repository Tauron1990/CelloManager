using AltaSoft.DomainPrimitives;

namespace CelloManager.Core.Data;

public readonly partial struct SpoolLenght : IDomainValue<double>
{
    public static PrimitiveValidationResult Validate(double value) 
        => value < -2 ? PrimitiveValidationResult.Error("Länge darf nicht negativ sein") : PrimitiveValidationResult.Ok;
}