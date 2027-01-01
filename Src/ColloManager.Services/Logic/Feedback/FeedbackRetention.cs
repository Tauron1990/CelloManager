using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Feedback;

/// <summary>How long closed feedback is kept. The type name is part of the stored data.</summary>
public sealed record FeedbackRetention([property: JsonRequired] int Months)
{
    public const int MinMonths = 1;

    public const int MaxMonths = 120;

    public static FeedbackRetention Default { get; } = new(24);

    /// <summary>Returns the reason for the user why the value must not be used, or null if it is valid.</summary>
    public string? FindProblem()
        => Months is >= MinMonths and <= MaxMonths ? null : $"Der Wert muss zwischen {MinMonths} und {MaxMonths} liegen.";

    public bool IsExpired(FeedbackEntry entry, DateTimeOffset now) => entry is { IsOpen: false, Closed: { } closed } && closed.AddMonths(Months) <= now;
}
