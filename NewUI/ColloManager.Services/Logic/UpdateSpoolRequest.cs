using ColloManager.Services.Data;

namespace ColloManager.Services.Logic;

public sealed record UpdateSpoolRequest(SpoolData OldData, SpoolName? Name, SpoolCategory? Category, SpoolAmount Amount, SpoolAmount NeedAmount);