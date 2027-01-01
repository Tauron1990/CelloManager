using System.Text.Json.Serialization;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Feedback;

/// <param name="Id">Created by the form, so that a repeated request does not create a second feedback.</param>
/// <param name="Kind">Kind of the feedback.</param>
/// <param name="Text">Text exactly as entered.</param>
/// <param name="Name">Name of the sender, or null.</param>
/// <param name="Context">Technical details.</param>
public sealed record FeedbackSubmission(EntityId Id, [property: JsonRequired] FeedbackKind Kind, string Text, string? Name, FeedbackContext Context)
{
    /// <summary>False if properties are missing in the JSON or contain what the form never sends.</summary>
    public bool IsComplete() => Id.IsInitialized() && Enum.IsDefined(Kind) && Text is not null && Context is not null && Context.IsComplete();

    /// <summary>Returns the reason for the user why the input must not be used, or null if it is valid.</summary>
    public string? FindProblem() => FeedbackRules.CheckText(Text) ?? FeedbackRules.CheckName(Name);
}
