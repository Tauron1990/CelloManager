using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.SpoolManager;

public sealed record UpdateSpoolRequest(SpoolData OldData, SpoolName? Name, SpoolCategory? Category, SpoolAmount Amount, SpoolAmount NeedAmount);