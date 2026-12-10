using CelloManager.Core.Data;

namespace CelloManager.Core.Logic;

public sealed record ValidateNameRequest(SpoolName? Name, SpoolCategory? Category);