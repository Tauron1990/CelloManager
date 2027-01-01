// ReSharper disable All

using System.Collections.Immutable;
using System.Reflection;
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using Flare.Abstractions;
using Flare.Components;
using Flare.Components.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>The page of the jobs. In the browser it is 1 a.m. on 09.01.2027, on the server still 08.01.2027.</summary>
public abstract class JobTestContext : FeedbackTestContext
{
    private protected const string NewTitle = "Neuer Auftrag";
    private protected const string EditTitle = "Auftrag bearbeiten";
    private protected const string DeleteTitle = "Auftrag löschen?";

    private static readonly DateTimeOffset Now = new(2027, 1, 8, 12, 0, 0, TimeSpan.Zero);

    private readonly ViewportProxy _viewport;

    protected JobTestContext()
    {
        IBrowserViewportService viewport = DispatchProxy.Create<IBrowserViewportService, ViewportProxy>();
        _viewport = (ViewportProxy)(object)viewport;
        Services.AddScoped(_ => viewport);
        Services.AddSingleton<TimeProvider>(new FixedTime());
    }

    /// <summary>All messages that the user saw in snackbars.</summary>
    private protected List<string> Snackbars { get; } = [];

    /// <summary>The width of the window at the next rendering.</summary>
    private protected Breakpoint Width
    {
        set => _viewport.Current = value;
    }

    private protected static JobPart Part(string name = "50", string category = "Matt", string? label = null, DateTimeOffset? completed = null)
        => new(EntityId.CreateNew(), label, SpoolName.From(name), SpoolCategory.From(category), 1, 70, 100, 2500, completed);

    private protected static Job Job(string name, params ImmutableList<JobPart> parts)
    {
        ImmutableList<JobPart> all = parts.IsEmpty ? [Part()] : parts;
        return new Job(
            EntityId.CreateNew(), EntityId.CreateNew(), name, null, new DateOnly(2027, 1, 15), JobUrgency.Normal, all,
            all.TrueForAll(part => !part.IsOpen) ? all.Max(part => part.Completed) : null);
    }

    private protected IRenderedComponent<JobsPage> OpenPage()
    {
        Services.GetRequiredService<ISnackbarService>().OnShow += message => Snackbars.Add(message.Text);
        return Render<JobsPage>();
    }

    private protected async Task ChangeWidth(IRenderedComponent<JobsPage> page, Breakpoint breakpoint)
    {
        foreach (Func<Breakpoint, Task> handler in _viewport.Handlers.ToList())
        {
            await page.InvokeAsync(() => handler(breakpoint));
        }
    }

    private protected static IElement Panel(IRenderedComponent<JobsPage> page, string tab)
    {
        IElement button = Assert.Single(page.FindAll("[role=tab]"), element => element.TextContent.Trim() == tab);
        return page.Find($"[role=tabpanel][aria-labelledby='{button.Id}']");
    }

    private protected static IElement Open(IRenderedComponent<JobsPage> page) => Panel(page, "Offen");

    private protected static IElement Completed(IRenderedComponent<JobsPage> page) => Panel(page, "Abgeschlossen");

    private protected static IReadOnlyList<IElement> Rows(IElement panel) => [.. panel.QuerySelectorAll("tbody tr")];

    private protected static IReadOnlyList<IElement> Cards(IElement panel) => [.. panel.QuerySelectorAll(".flare-card")];

    /// <summary>Waits until the row exists that contains all texts.</summary>
    private protected static IElement Row(IRenderedComponent<JobsPage> page, string tab, params string[] texts)
    {
        page.WaitForAssertion(() => Assert.Single(Rows(Panel(page, tab)), row => Contains(row, texts)));
        return Rows(Panel(page, tab)).Single(row => Contains(row, texts));
    }

    private protected static bool Contains(IElement element, params string[] texts)
        => texts.All(text => Text(element).Contains(text, StringComparison.Ordinal));

    private protected static string Text(IElement element) => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Opens the menu of the row and selects an entry.</summary>
    private protected static async Task SelectAction(IRenderedComponent<JobsPage> page, IElement row, string text)
    {
        await row.QuerySelector("button[aria-haspopup]")!.ClickAsync();
        page.WaitForAssertion(() => Assert.Contains(page.FindAll("[role=menuitem]"), item => item.TextContent.Trim() == text));
        await page.FindAll("[role=menuitem]").Single(item => item.TextContent.Trim() == text).ClickAsync();
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private class ViewportProxy : DispatchProxy
    {
        public Breakpoint Current { get; set; } = Breakpoint.Lg;

        public List<Func<Breakpoint, Task>> Handlers { get; } = [];

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if(args?.FirstOrDefault() is Func<Breakpoint, Task> handler)
            {
                return Subscribe(handler);
            }

            return targetMethod!.ReturnType == typeof(ValueTask<IAsyncDisposable>)
                ? ValueTask.FromResult<IAsyncDisposable>(new Subscription())
                : targetMethod.ReturnType.IsValueType ? Activator.CreateInstance(targetMethod.ReturnType) : null;
        }

        private async ValueTask<IAsyncDisposable> Subscribe(Func<Breakpoint, Task> handler)
        {
            Handlers.Add(handler);
            await handler(Current);
            return new Subscription();
        }
    }

    private sealed class Subscription : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
