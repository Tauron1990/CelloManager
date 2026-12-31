using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.SpoolManager;

public sealed record OldValidateNameRequest(SpoolData Old, SpoolName? Name, SpoolCategory? Category);