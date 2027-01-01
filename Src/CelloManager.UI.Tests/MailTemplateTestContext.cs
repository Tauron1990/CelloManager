// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Mails;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>Shared helpers of the tests of the page "E-Mails".</summary>
public abstract class MailTemplateTestContext : EditorTestContext
{
    protected const string Dialog = "[role=dialog]";

    protected static MailTemplate Template(string name, string recipient = "a@example.com")
        => MailTemplate.CreateExample() with { Name = name, Recipient = recipient };

    protected static MailField NewField(string label, string placeholder, MailFieldKind kind = MailFieldKind.Text, bool isRequired = false, string defaultValue = "", params string[] options)
        => new(label, placeholder, kind, isRequired, defaultValue, [.. options]);

    protected static IElement TextButton(IRenderedComponent<Emails> page, string text)
        => Assert.Single(page.FindAll("button"), button => button.TextContent.Trim() == text);

    /// <summary>Clicks the button as soon as it is enabled.</summary>
    protected static async Task Click(IRenderedComponent<Emails> page, string text)
    {
        page.WaitForAssertion(() => Assert.False(TextButton(page, text).HasAttribute("disabled")));
        await TextButton(page, text).ClickAsync();
    }

    protected static async Task ClickLabelled(IRenderedComponent<Emails> page, string label)
    {
        page.WaitForAssertion(() => Assert.False(Labelled(page, label).HasAttribute("disabled")));
        await Labelled(page, label).ClickAsync();
    }

    protected static IElement Labelled(IRenderedComponent<Emails> page, string label)
        => Assert.Single(page.FindAll("button"), button => button.GetAttribute("aria-label") == label);

    protected static void AssertDisabled(IRenderedComponent<Emails> page, string text, bool expected)
        => page.WaitForAssertion(() => Assert.Equal(expected, TextButton(page, text).HasAttribute("disabled")));

    /// <summary>All controls with the label in the order of the page; a required field may append a marker to the label.</summary>
    protected static IElement[] Controls(IRenderedComponent<Emails> page, string label)
        =>
        [
            // A selection refers to its label, all other controls are referred to.
            .. page.FindAll("label[for], .flare-select > [id]")
                   .Where(candidate => candidate.TextContent.Trim().TrimEnd('*').Trim() == label)
                   .Select(candidate => page.Find(candidate.GetAttribute("for") is { } id ? $"[id='{id}']" : $"[aria-labelledby='{candidate.Id}']")),
        ];

    protected static IElement Control(IRenderedComponent<Emails> page, string label) => Assert.Single(Controls(page, label));

    protected static string Value(IElement control) => (control.GetAttribute("value") ?? control.TextContent).ReplaceLineEndings("\n");

    /// <summary>Types into the control. The browser sends numbers with a point, whatever it displays.</summary>
    protected static Task Input(IRenderedComponent<Emails> page, string label, string value, int index = 0) => Controls(page, label)[index].InputAsync(value);

    /// <summary>Turns the switch with the label on or off.</summary>
    protected static Task Switch(IRenderedComponent<Emails> page, string label, bool value, int index = 0)
        => page.FindAll("label").Where(candidate => candidate.TextContent.Trim() == label && candidate.QuerySelector("input[role=switch]") is not null)
               .ElementAt(index).QuerySelector("input[role=switch]")!.ChangeAsync(value);

    protected static async Task Select(IRenderedComponent<Emails> page, string label, string option, int index = 0)
    {
        await Controls(page, label)[index].ClickAsync();
        await page.FindAll("[role=option]").Single(candidate => candidate.TextContent.Trim() == option).ClickAsync();
    }

    protected static void AssertText(IRenderedComponent<Emails> page, string expected)
        => page.WaitForAssertion(() => Assert.Contains(expected, PageText(page), StringComparison.Ordinal));

    protected static string PageText(IRenderedComponent<Emails> page) => string.Concat(page.Nodes.Select(node => node.TextContent));

    protected string[] OpenedLinks()
        => [.. Services.GetRequiredService<BunitNavigationManager>().History.Select(entry => entry.Uri).Where(uri => uri.StartsWith("mailto:", StringComparison.Ordinal)).Reverse()];

    private protected static MailValue Entered(string placeholder, MailFieldKind kind, string value) => new(placeholder, kind, value);
}
