using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Https;

/// <summary>The input to which a rejection belongs.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<HttpsField>))]
public enum HttpsField
{
    None = 0,
    Port = 1,
    CertificateFile = 2,
    KeyFile = 3,
    Password = 4,
}
