using System;
using AltaSoft.DomainPrimitives;
using Be.Vlaanderen.Basisregisters.Generators.Guid;

#pragma warning disable MA0097

namespace CelloManager.Core.Data;

public readonly partial struct EntityId : IDomainValue<Guid>
{
    public static PrimitiveValidationResult Validate(Guid value) 
        => value == Guid.Empty ? PrimitiveValidationResult.Error("EntityId cannot be empty") : PrimitiveValidationResult.Ok;

    public static EntityId Create(Guid namespaceValue, string idValue) => Deterministic.Create(namespaceValue, idValue);

    public static EntityId CreateNew() => Guid.CreateVersion7();
}