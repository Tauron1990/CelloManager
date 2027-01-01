// ReSharper disable All

namespace CelloManager.UI.Tests;

/// <summary>A browser whose clipboard can be switched off, as over plain HTTP.</summary>
internal sealed class FakeBrowserFeatures : IBrowserFeatures
{
    public const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36 Edg/143.0.0.0";

    public bool HasClipboard { get; set; } = true;

    /// <summary>False if the browser refuses in spite of having a clipboard.</summary>
    public bool AllowsCopy { get; set; } = true;

    public string? Clipboard { get; private set; }

    public Task<string> GetUserAgent() => Task.FromResult(UserAgent);

    public Task<bool> CanCopy() => Task.FromResult(HasClipboard);

    public Task<bool> Copy(string text)
    {
        if(AllowsCopy) Clipboard = text;
        return Task.FromResult(AllowsCopy);
    }
}
