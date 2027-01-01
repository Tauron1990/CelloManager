using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Https;

[JsonConverter(typeof(JsonStringEnumConverter<HttpsRestart>))]
public enum HttpsRestart
{
    None = 0,

    /// <summary>The server restarts by itself in a moment.</summary>
    Running = 1,

    /// <summary>Somebody has to restart the server, because it was not started by the start script.</summary>
    ByHand = 2,
}
