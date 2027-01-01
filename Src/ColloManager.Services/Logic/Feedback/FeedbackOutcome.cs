namespace ColloManager.Services.Logic.Feedback;

public enum FeedbackOutcome
{
    Done = 0,

    /// <summary>The feedback does not exist (any more).</summary>
    NotFound = 1,

    /// <summary>Changes are only possible on the PC of the server.</summary>
    Forbidden = 2,

    /// <summary>The input breaks a rule.</summary>
    Invalid = 3,
}
