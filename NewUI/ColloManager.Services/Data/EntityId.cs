using Be.Vlaanderen.Basisregisters.Generators.Guid;
using Vogen;

#pragma warning disable MA0097

[assembly: VogenDefaults(conversions: Conversions.SystemTextJson, toPrimitiveCasting: CastOperator.Implicit, fromPrimitiveCasting: CastOperator.Implicit)]

namespace ColloManager.Services.Data;

[ValueObject<Guid>]
public readonly partial struct EntityId
{
    public static EntityId Create(Guid namespaceValue, string idValue) => Deterministic.Create(namespaceValue, idValue);

    public static EntityId CreateNew() => Guid.CreateVersion7();

    private static Validation Validate(Guid input)
    {
        bool isValid = input != Guid.Empty && input != Guid.AllBitsSet;
        return isValid ? Validation.Ok : Validation.Invalid("Id darf nicht Leer sein");
    }
}