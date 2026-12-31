// ReSharper disable All

namespace CelloManager.UI.Tests;

/// <summary>Records reloads instead of leaving the page.</summary>
internal sealed class FakePageReloader : IPageReloader
{
    public string? Remembered { get; set; }

    public bool CanRemember { get; set; } = true;

    public int Reloads { get; private set; }

    public Task<string?> GetRememberedVersion() => Task.FromResult(Remembered);

    public Task<bool> Remember(string version)
    {
        if(CanRemember) Remembered = version;
        return Task.FromResult(CanRemember);
    }

    public Task Forget()
    {
        Remembered = null;
        return Task.CompletedTask;
    }

    public Task Reload()
    {
        Reloads++;
        return Task.CompletedTask;
    }
}
