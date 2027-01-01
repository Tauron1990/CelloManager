using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Jobs;

/// <summary>How long completed jobs are kept. The type name is part of the stored data.</summary>
public sealed record JobRetention([property: JsonRequired] int Months)
{
    public const int MinMonths = 1;

    public const int MaxMonths = 120;

    public static JobRetention Default { get; } = new(24);

    /// <summary>Returns the reason for the user why the value must not be used, or null if it is valid.</summary>
    public string? FindProblem() => throw new NotImplementedException();

    public bool IsExpired(DateTimeOffset completed, DateTimeOffset now) => throw new NotImplementedException();
}
