using CelloManager.Core.Data;

namespace CelloManager.Core.Logic;

public sealed record OldValidateNameRequest(ReadySpoolModel Old, SpoolName? Name, SpoolCategory? Category);