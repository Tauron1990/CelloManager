namespace ColloManager.Services.Data;

/// <summary>The amount of one ordered spool according to the delivery note; 0 means that nothing arrived.</summary>
public sealed record DeliveredSpool(EntityId SpoolId, SpoolAmount Amount);
