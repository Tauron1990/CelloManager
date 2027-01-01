using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Feedback;

/// <summary>The numbers are part of the database, the names of the JSON.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FeedbackState>))]
public enum FeedbackState
{
    New = 0,
    Accepted = 1,
    Done = 2,
    Rejected = 3,
}
