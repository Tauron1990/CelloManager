using System.Diagnostics.CodeAnalysis;

namespace CelloManager.Core;

/// <summary>Knows the running background work, because databases are only compacted while there is no other.</summary>
public sealed class BackgroundWork
{
    private readonly Lock _lock = new();
    private readonly List<Lease> _running = [];

    /// <summary>Registers work that never waits for other work. It ends when the result is disposed.</summary>
    public IDisposable Begin(BackgroundWorkKind kind)
    {
        lock (_lock)
        {
            return Add(kind);
        }
    }

    /// <summary>Registers work only if no other is running; otherwise returns false and the kind of the other work.</summary>
    public bool TryBeginAlone(BackgroundWorkKind kind, [NotNullWhen(true)] out IDisposable? work, out BackgroundWorkKind obstacle)
    {
        lock (_lock)
        {
            if(_running.Count > 0)
            {
                work = null;
                obstacle = _running[0].Kind;
                return false;
            }

            work = Add(kind);
            obstacle = default;
            return true;
        }
    }

    private Lease Add(BackgroundWorkKind kind)
    {
        Lease lease = new(this, kind);
        _running.Add(lease);
        return lease;
    }

    private void End(Lease lease)
    {
        lock (_lock)
        {
            _running.Remove(lease);
        }
    }

    private sealed class Lease(BackgroundWork owner, BackgroundWorkKind kind) : IDisposable
    {
        public BackgroundWorkKind Kind => kind;

        public void Dispose() => owner.End(this);
    }
}
