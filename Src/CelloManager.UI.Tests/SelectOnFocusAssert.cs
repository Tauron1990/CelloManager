// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>Number fields whose content the browser selects on focus.</summary>
internal static class SelectOnFocusAssert
{
    /// <summary>A selection requested by .NET arrives late on the server renderer and takes the focus back from the next field.</summary>
    public static async Task BrowserSelects(BunitJSInterop interop, IEnumerable<IElement> fields, int expectedCount)
    {
        IElement[] all = [.. fields];
        Assert.Equal(expectedCount, all.Length);
        Assert.All(all, field => Assert.True(field.HasAttribute("data-select-on-focus"), field.OuterHtml));

        foreach (IElement field in all)
        {
            await field.FocusAsync(new());
        }

        Assert.DoesNotContain(interop.Invocations, call => call.Identifier.Contains("select", StringComparison.OrdinalIgnoreCase));
    }
}
