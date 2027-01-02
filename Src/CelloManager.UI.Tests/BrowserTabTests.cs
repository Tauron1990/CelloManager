// ReSharper disable All

using Bunit;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>Opening a new tab through the script of the library.</summary>
public sealed class BrowserTabTests : BunitContext
{
    private const string Module = "./_content/CelloManager.UI/browserFeatures.js";
    private const string Address = "api/document-manager/view/orders";

    [Theory]
    [InlineData("opened", TabResult.Opened)]
    [InlineData("blocked", TabResult.Blocked)]
    [InlineData("", TabResult.Failed)]
    public async Task AnswerOfTheScriptDecides(string answer, TabResult expected)
    {
        BunitJSModuleInterop module = JSInterop.SetupModule(Module);
        module.Setup<string>("openTab", Address).SetResult(answer);

        Assert.Equal(expected, await CreateFeatures().OpenTab(Address));
    }

    [Fact]
    public async Task ErrorInTheScriptIsAFailure()
    {
        BunitJSModuleInterop module = JSInterop.SetupModule(Module);
        module.Setup<string>("openTab", Address).SetException(new JSException("not available"));

        Assert.Equal(TabResult.Failed, await CreateFeatures().OpenTab(Address));
    }

    [Fact]
    public async Task ScriptThatIsNotLoadedIsAFailure()
        => Assert.Equal(TabResult.Failed, await new BrowserFeatures(new BrokenRuntime(), NullLogger<BrowserFeatures>.Instance).OpenTab(Address));

    private BrowserFeatures CreateFeatures() => new(JSInterop.JSRuntime, NullLogger<BrowserFeatures>.Instance);

    private sealed class BrokenRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => throw new JSException("Failed to fetch dynamically imported module");

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);
    }
}
