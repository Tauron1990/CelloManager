namespace ColloManager.Services.Logic.Https;

/// <param name="Outcome">Result of the change.</param>
/// <param name="Reason">Reason of a rejection for the user.</param>
/// <param name="Field">The input to which the reason belongs.</param>
public sealed record HttpsResult(HttpsOutcome Outcome, string? Reason = null, HttpsField Field = HttpsField.None)
{
    public static HttpsResult Done { get; } = new(HttpsOutcome.Done);

    public static HttpsResult Forbidden { get; } = new(HttpsOutcome.Forbidden);

    public static HttpsResult Rejected(string reason, HttpsField field = HttpsField.None) => new(HttpsOutcome.Rejected, reason, field);
}
