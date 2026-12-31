using Microsoft.Extensions.Hosting;

namespace CelloManager.Core.Logic.Updates;

/// <summary>Uses the normal shutdown, which finishes open requests and stores all accepted data.</summary>
public sealed class ServerRestart(IHostApplicationLifetime lifetime) : IServerRestart
{
    private volatile bool _isRequested;

    /// <summary>Whether the program has to end with <see cref="UpdateStartup.RestartExitCode" />.</summary>
    public bool IsRequested => _isRequested;

    public void Restart()
    {
        _isRequested = true;
        lifetime.StopApplication();
    }
}
