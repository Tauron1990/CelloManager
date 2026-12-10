namespace CelloManager.Core.Data;

public sealed record OrderedSpool(EntityId SpoolId, SpoolName Name, SpoolAmount Amount);