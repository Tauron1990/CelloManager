using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Updates;

public static class UpdateModule
{
    /// <param name="services">The service collection to extend.</param>
    /// <param name="appVersion">Version of the running program.</param>
    /// <param name="installation">The installation of the running program, or null outside of one.</param>
    /// <param name="isFirstStart">Whether the supervisor waits for the confirmation of this version.</param>
    /// <param name="databaseDirectory">Folder of the databases.</param>
    /// <param name="isEnabled">Whether this server may ask for releases and install them.</param>
    public static void Config(IServiceCollection services, Version appVersion, Installation? installation, bool isFirstStart, string databaseDirectory, bool isEnabled)
    {
        services.AddSingleton(TimeProvider.System)
                .AddSingleton<IReleaseSource>(_ => new GitHubReleaseSource(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, ServerPlatform.Current)) // The source has its own limits.
                .AddSingleton<ServerRestart>()
                .AddSingleton<IServerRestart>(provider => provider.GetRequiredService<ServerRestart>());
        AddInstaller(services, installation, databaseDirectory);

        services.AddSingleton(provider => new UpdateManager(
                                                  appVersion,
                                                  installation,
                                                  ServerPlatform.Current,
                                                  provider.GetRequiredService<IReleaseSource>(),
                                                  provider.GetRequiredService<IUpdateInstaller>(),
                                                  provider.GetRequiredService<IServerRestart>(),
                                                  provider.GetRequiredService<BackgroundWork>(),
                                                  provider.GetRequiredService<TimeProvider>(),
                                                  provider.GetRequiredService<ILogger<UpdateManager>>(),
                                                  isEnabled))
                .AddSingleton<IUpdateManager>(provider => provider.GetRequiredService<UpdateManager>());
        if(isEnabled) services.AddHostedService<UpdateCheckService>();

        // Also without updates, because it confirms an update that was started before.
        services.AddSingleton(provider => new InstallationStartUp(
                                  installation,
                                  isFirstStart,
                                  provider.GetService<UpdateInstaller>(),
                                  provider.GetRequiredService<UpdateManager>(),
                                  provider.GetRequiredService<TimeProvider>(),
                                  provider.GetRequiredService<ILogger<InstallationStartUp>>()))
                .AddHostedService(provider => provider.GetRequiredService<InstallationStartUp>());
    }

    private static void AddInstaller(IServiceCollection services, Installation? installation, string databaseDirectory)
    {
        if(installation is null)
        {
            services.AddSingleton<IUpdateInstaller, UnavailableInstaller>();
            return;
        }

        services.AddSingleton(provider => new UpdateInstaller(
                                  installation,
                                  ServerPlatform.Current,
                                  databaseDirectory,
                                  provider.GetRequiredService<IReleaseSource>(),
                                  FolderSpace.Measure,
                                  provider.GetRequiredService<TimeProvider>(),
                                  provider.GetRequiredService<ILogger<UpdateInstaller>>()))
                .AddSingleton<IUpdateInstaller>(provider => provider.GetRequiredService<UpdateInstaller>());
    }
}
