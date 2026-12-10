using AltaSoft.DomainPrimitives;

namespace CelloManager.Core.Data;

public readonly partial struct SpoolAmount : IDomainValue<int>
{
    public static PrimitiveValidationResult Validate(int value) => PrimitiveValidationResult.Ok;
    
    public static int To(SpoolAmount? value) => value.GetValueOrDefault(0);
}