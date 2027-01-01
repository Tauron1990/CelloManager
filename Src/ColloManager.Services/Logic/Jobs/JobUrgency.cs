using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Jobs;

/// <summary>The numbers are part of the database and give the order of the list, the names are part of the JSON.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<JobUrgency>))]
public enum JobUrgency
{
    Normal = 0,
    Rush = 1,
    Urgent = 2,
}
