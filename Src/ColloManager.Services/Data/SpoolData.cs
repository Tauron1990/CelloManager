namespace ColloManager.Services.Data;

public sealed record SpoolData(EntityId Id, SpoolName Name, SpoolCategory Category, SpoolAmount Amount, SpoolAmount NeedAmount) : IHasId
{
    private static readonly Guid Namespace = new(0x1411CE20, 0x52DF, 0x443B, 0x83, 0xD1, 0xB3, 0x5, 0x7F, 0xFE, 0x82, 0x4F) /* 1411CE20-52DF-443B-83D1-B3057FFE824F */;

    public static EntityId CreateId(SpoolName name, SpoolCategory category) => EntityId.Create(Namespace, $"{name}-{category}");

    public static SpoolData New(SpoolName name, SpoolCategory category, SpoolAmount amount, SpoolAmount needAmount)
        => new(CreateId(name, category), name, category, amount, needAmount);
}