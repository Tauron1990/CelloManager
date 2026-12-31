using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.Hosting;

namespace CelloManager.Core.Logic.Updates;

/// <summary>Checks shortly after the start and then once a day, without delaying the start.</summary>
public sealed class UpdateCheckService(IUpdateManager manager, TimeProvider timeProvider) : BackgroundService
{
    public static readonly TimeSpan FirstCheck = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => throw new NotImplementedException();
}
