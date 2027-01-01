using System.Text.Json.Serialization;
using ColloManager.Services.Logic.Logging;

namespace ColloManager.Services.Logic.Feedback;

/// <summary>A warning or an error that was reported shortly before the feedback.</summary>
public sealed record FeedbackMessage(
    [property: JsonRequired] DateTimeOffset Time,
    [property: JsonRequired] bool IsServer,
    [property: JsonRequired] LogSeverity Severity,
    string Text);
