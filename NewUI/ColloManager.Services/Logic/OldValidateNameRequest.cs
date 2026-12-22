using ColloManager.Services.Data;

namespace ColloManager.Services.Logic;

public sealed record OldValidateNameRequest(SpoolData Old, SpoolName? Name, SpoolCategory? Category);