using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.Hosting;

namespace CelloManager.Core.Logic.Updates;

/// <summary>Checks shortly after the start and then once a day, without delaying the start.</summary>
public sealed class UpdateCheckService(IUpdateManager manager, TimeProvider timeProvider) : BackgroundService
{
    public static readonly TimeSpan FirstCheck = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(FirstCheck, timeProvider, stoppingToken).ConfigureAwait(false);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await manager.Check().ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The manager reports failures itself; the next check follows as usual.
            }

            await Task.Delay(Interval, timeProvider, stoppingToken).ConfigureAwait(false);
        }
    }
}
