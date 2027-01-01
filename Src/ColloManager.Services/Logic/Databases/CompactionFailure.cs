namespace ColloManager.Services.Logic.Databases;

/// <param name="Database">File name of the database, for example spools.db.</param>
/// <param name="Reason">Reason for the user.</param>
public sealed record CompactionFailure(string Database, string Reason);
