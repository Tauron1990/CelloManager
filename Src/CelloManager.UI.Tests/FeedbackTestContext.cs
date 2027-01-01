// ReSharper disable All

using System.Collections.Immutable;
using AngleSharp.Dom;
using Bunit;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>Finds the controls of the dialogs for feedback by what the user reads.</summary>
public abstract class FeedbackTestContext : EditorTestContext
{
    private protected static readonly DateTimeOffset Time = new(2026, 12, 31, 18, 40, 0, TimeSpan.Zero);

    private protected static FeedbackEntry Entry(string text, FeedbackState state = FeedbackState.New, int minutes = 0, params ImmutableList<FeedbackMessage> messages)
        => new(
            EntityId.CreateNew(), FeedbackKind.Problem, text, null, Time.AddMinutes(minutes),
            new FeedbackContext("3.2.0", "Bestellungen", "/Orders", "Edge 143 unter Windows", messages), state, null,
            state is FeedbackState.Done or FeedbackState.Rejected ? Time : null);

    private protected static IElement? FindDialog<T>(IRenderedComponent<T> page, string text) where T : IComponent
        => page.FindAll("[role=dialog], [role=alertdialog]").FirstOrDefault(dialog => dialog.LocalName != "nav" && dialog.TextContent.Contains(text, StringComparison.Ordinal));

    private protected static IElement Dialog<T>(IRenderedComponent<T> page, string text) where T : IComponent
    {
        page.WaitForAssertion(() => Assert.NotNull(FindDialog(page, text)));
        return FindDialog(page, text)!;
    }

    private protected static void AssertClosed<T>(IRenderedComponent<T> page, string text) where T : IComponent
        => page.WaitForAssertion(() => Assert.Null(FindDialog(page, text)));

    /// <summary>A required field may append a marker to the label.</summary>
    private protected static IElement Field<T>(IRenderedComponent<T> page, IElement area, string label) where T : IComponent
    {
        IElement element = Assert.Single(
            area.QuerySelectorAll("label[for]"),
            candidate => string.Equals(candidate.TextContent.Trim().TrimEnd('*').Trim(), label, StringComparison.Ordinal));
        return page.Find($"[id='{element.GetAttribute("for")}']");
    }

    private protected static IElement Radio(IElement area, string label)
        => Assert.Single(area.QuerySelectorAll("label"), candidate => candidate.TextContent.Trim() == label && candidate.QuerySelector("input[type=radio]") is not null)
                 .QuerySelector("input[type=radio]")!;
}
