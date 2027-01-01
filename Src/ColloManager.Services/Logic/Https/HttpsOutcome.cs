using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Https;

[JsonConverter(typeof(JsonStringEnumConverter<HttpsOutcome>))]
public enum HttpsOutcome
{
    Done = 0,

    /// <summary>The request did not come from the PC of the server.</summary>
    Forbidden = 1,

    /// <summary>Nothing was changed; the reason is for the user.</summary>
    Rejected = 2,
}
