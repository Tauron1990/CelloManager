using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CelloManager.Core.Data;

internal sealed record DataModuleConfiguration(string? SpoolDatabasePath = null, string? TaskDatabasePath = null, IInterceptor? DatabaseInterceptor = null);