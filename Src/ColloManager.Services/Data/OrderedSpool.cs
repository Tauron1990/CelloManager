namespace ColloManager.Services.Data;

public sealed record OrderedSpool(EntityId SpoolId, SpoolCategory Category, SpoolName Name, SpoolAmount Amount);