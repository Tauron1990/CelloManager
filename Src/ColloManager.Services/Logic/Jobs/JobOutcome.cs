using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Jobs;

[JsonConverter(typeof(JsonStringEnumConverter<JobOutcome>))]
public enum JobOutcome
{
    Done = 0,

    /// <summary>The job or the part does not exist (any more).</summary>
    NotFound = 1,

    /// <summary>The job has changed since the input was started.</summary>
    Changed = 2,

    /// <summary>The job was completed since the input was started.</summary>
    AlreadyCompleted = 3,

    /// <summary>The input breaks a rule.</summary>
    Invalid = 4,
}
