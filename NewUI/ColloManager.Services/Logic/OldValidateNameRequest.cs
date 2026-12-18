using SpoolCategory = ColloManager.Services.Data.SpoolCategory;
using SpoolName = ColloManager.Services.Data.SpoolName;

namespace ColloManager.Services.Logic;

public sealed record OldValidateNameRequest(ReadySpoolModel Old, SpoolName? Name, SpoolCategory? Category);