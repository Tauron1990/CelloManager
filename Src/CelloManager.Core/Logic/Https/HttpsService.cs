using Microsoft.Extensions.Hosting;

namespace CelloManager.Core.Logic.Https;

/// <summary>Creates the certificate before the first connection and then keeps it up to date.</summary>
public sealed class HttpsService(HttpsServer server, TimeProvider timeProvider) : BackgroundService
{
    // A replaced file is to be used within a minute.
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        server.Check();
        return base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if(!server.IsActive) return;

        using PeriodicTimer timer = new(Interval, timeProvider);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false)) server.Check();
        }
        catch (OperationCanceledException)
        {
            // The server ends.
        }
    }
}
