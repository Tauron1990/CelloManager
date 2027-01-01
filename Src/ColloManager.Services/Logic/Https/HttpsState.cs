using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Https;

[JsonConverter(typeof(JsonStringEnumConverter<HttpsState>))]
public enum HttpsState
{
    Off = 0,
    Running = 1,

    /// <summary>Turned on, but not available; <see cref="HttpsStatus.Problem" /> names the reason.</summary>
    Faulted = 2,
}
