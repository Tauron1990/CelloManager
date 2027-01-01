using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Feedback;

/// <summary>Whether feedback can be changed from here, and if not, the reason as far as it needs an explanation.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FeedbackAccess>))]
public enum FeedbackAccess
{
    // Zero, so that whatever is unknown allows nothing.
    ReadOnly = 0,
    ServerPc = 1,
    Proxy = 2,
    Container = 3,
}
