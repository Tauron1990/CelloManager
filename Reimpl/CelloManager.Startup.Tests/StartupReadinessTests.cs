using CelloManager;
using CelloManager.Core.Data;
using CelloManager.Data;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CelloManager.Startup.Tests;

public sealed class StartupReadinessTests
{
    [Fact]
    public async Task HostStartupCompletesAfterRepositoriesAreInitialized()
    {
        string directory = Path.Combine(Path.GetTempPath(), "CelloManager.Startup.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string spoolDatabasePath = Path.Combine(directory, "spools.db");
        string taskDatabasePath = Path.Combine(directory, "tasks.db");
        AppServiceHost host = new(new DataModuleConfiguration(spoolDatabasePath, taskDatabasePath));
        bool hostBuilt = false;

        try
        {
            host.Build([]);
            hostBuilt = true;

            Task startupTask = host.StartAsync(TestContext.Current.CancellationToken);
            await startupTask.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

            Assert.True(startupTask.IsCompletedSuccessfully);
            Assert.True(File.Exists(spoolDatabasePath));
            Assert.Empty(host.Activate<SpoolRepository>().SpoolItems);
        }
        finally
        {
            if (hostBuilt)
            {
                await host.Activate<DataOperationManager>().Shutdown();
            }

            await host.DisposeAsync();
            SqliteConnection.ClearAllPools();
            Directory.Delete(directory, recursive: true);
        }
    }
}
