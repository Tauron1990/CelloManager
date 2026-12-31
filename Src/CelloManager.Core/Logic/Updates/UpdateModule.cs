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
    public static void Config(IServiceCollection services, Version appVersion, Installation? installation, bool isFirstStart, string databaseDirectory)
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
                                                  provider.GetRequiredService<TimeProvider>(),
                                                  provider.GetRequiredService<ILogger<UpdateManager>>()))
                .AddSingleton<IUpdateManager>(provider => provider.GetRequiredService<UpdateManager>())
                .AddHostedService<UpdateCheckService>();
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
                                  directory => new FolderSpace(string.Empty, GetFreeSpace(directory)),
                                  provider.GetRequiredService<TimeProvider>(),
                                  provider.GetRequiredService<ILogger<UpdateInstaller>>()))
                .AddSingleton<IUpdateInstaller>(provider => provider.GetRequiredService<UpdateInstaller>());
    }

    // Windows does not tell the free space of a network path this way.
    private static long GetFreeSpace(string directory)
    {
        string root = Path.GetPathRoot(Path.GetFullPath(directory)) ?? string.Empty;
        return root.Length == 0 || root.StartsWith(@"\\", StringComparison.Ordinal) ? long.MaxValue : new DriveInfo(root).AvailableFreeSpace;
    }
}
