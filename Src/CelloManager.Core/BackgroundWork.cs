using System.Diagnostics.CodeAnalysis;

namespace CelloManager.Core;

/// <summary>Knows the running background work, because databases are only compacted while there is no other.</summary>
public sealed class BackgroundWork
{
    /// <summary>Registers work that never waits for other work. It ends when the result is disposed.</summary>
    public IDisposable Begin(BackgroundWorkKind kind) => throw new NotImplementedException();

    /// <summary>Registers work only if no other is running; otherwise returns false and the kind of the other work.</summary>
    public bool TryBeginAlone(BackgroundWorkKind kind, [NotNullWhen(true)] out IDisposable? work, out BackgroundWorkKind obstacle)
        => throw new NotImplementedException();
}
