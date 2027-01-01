using ColloManager.Services.Logic.Https;

namespace CelloManager.UI.ViewModels.Https;

/// <summary>A change that is only made after a confirmation.</summary>
public sealed record HttpsQuestion(string Title, string Text, string Confirmation, Func<Task<HttpsResult>> Change);
