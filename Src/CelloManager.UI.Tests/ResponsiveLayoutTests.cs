// ReSharper disable All

using System.Reflection;
using Bunit;
using CelloManager.UI.Layout;
using Flare.Components;
using Flare.Components.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>Changes the window width while the browser is still busy with the previous rendering, as resizing does.</summary>
public sealed class ResponsiveLayoutTests : EditorTestContext
{
    private readonly ViewportProxy _viewport;

    public ResponsiveLayoutTests()
    {
        IBrowserViewportService viewport = DispatchProxy.Create<IBrowserViewportService, ViewportProxy>();
        _viewport = (ViewportProxy)(object)viewport;
        Services.AddScoped(_ => viewport);
        Services.AddScoped(_ => DispatchProxy.Create<IOverlayJsService, SlowOverlayProxy>());
    }

    [Fact]
    public async Task ChangingTheWidthDoesNotBreakTheLayout()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        await WaitUntil(() => _viewport.Handler is not null);

        await ChangeWidth(layout, Breakpoint.Xs);
        await ChangeWidth(layout, Breakpoint.Lg);
        await ChangeWidth(layout, Breakpoint.Xs);

        Assert.False(Renderer.UnhandledException.IsCompleted, Renderer.UnhandledException.IsCompleted ? Renderer.UnhandledException.Result.ToString() : null);
        Assert.NotNull(layout.Find("nav[data-flare-top-layer][role=dialog]"));
    }

    [Fact]
    public async Task ClosingTheDrawerInANarrowWindowDoesNotBreakTheLayout()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        await WaitUntil(() => _viewport.Handler is not null);
        await ChangeWidth(layout, Breakpoint.Xs);

        await layout.Find("header > button[aria-expanded]").ClickAsync();
        await RenderRepeatedly(layout);

        Assert.False(Renderer.UnhandledException.IsCompleted, Renderer.UnhandledException.IsCompleted ? Renderer.UnhandledException.Result.ToString() : null);
        Assert.Equal("false", layout.Find("header > button[aria-expanded]").GetAttribute("aria-expanded"));
    }

    [Fact]
    public async Task MenuClosesWhenTheFormForFeedbackIsOpenedInANarrowWindow()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        await WaitUntil(() => _viewport.Handler is not null);
        await ChangeWidth(layout, Breakpoint.Xs);
        Assert.Equal("true", layout.Find("header > button[aria-expanded]").GetAttribute("aria-expanded"));

        await Button(layout.Find("nav"), "Melden").ClickAsync();
        await RenderRepeatedly(layout);

        Assert.False(Renderer.UnhandledException.IsCompleted, Renderer.UnhandledException.IsCompleted ? Renderer.UnhandledException.Result.ToString() : null);
        Assert.Equal("false", layout.Find("header > button[aria-expanded]").GetAttribute("aria-expanded"));
        Assert.Contains("Alle im Netzwerk können die Rückmeldung lesen.", layout.Markup, StringComparison.Ordinal);
    }

    private async Task ChangeWidth(IRenderedComponent<MainLayout> layout, Breakpoint breakpoint)
    {
        await layout.InvokeAsync(() => _viewport.Handler!(breakpoint));
        await RenderRepeatedly(layout);
    }

    private static async Task RenderRepeatedly(IRenderedComponent<MainLayout> layout)
    {
        for (int count = 0; count < 3; count++)
        {
            layout.Render();
        }

        await Task.Delay(300, Xunit.TestContext.Current.CancellationToken);
    }

    private class ViewportProxy : DispatchProxy
    {
        public Func<Breakpoint, Task>? Handler { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if(args?.FirstOrDefault() is Func<Breakpoint, Task> handler) Handler = handler;

            return targetMethod!.ReturnType == typeof(ValueTask<IAsyncDisposable>)
                ? ValueTask.FromResult<IAsyncDisposable>(new Subscription())
                : targetMethod.ReturnType.IsValueType ? Activator.CreateInstance(targetMethod.ReturnType) : null;
        }
    }

    private sealed class Subscription : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private class SlowOverlayProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod!.Name is nameof(IOverlayJsService.RaiseToTopLayerAsync) or nameof(IOverlayJsService.DropFromTopLayerAsync)
                ? new ValueTask(Task.Delay(15))
                : ValueTask.CompletedTask;
    }
}
