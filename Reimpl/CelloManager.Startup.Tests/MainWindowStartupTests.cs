using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CelloManager.Views;
using Xunit;
using System.Data.Common;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using CelloManager;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;
using CelloManager.Data;
using CelloManager.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Startup.Tests;

public sealed class MainWindowStartupTests
{
    [Fact]
    public async Task HostCleanupWaitsForStartupBeforeDrainingAndDisposing()
    {
        TaskCompletionSource startup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<string> cleanupOrder = [];

        Task cleanup = Bootstrapper.StopAfterStartupAsync(
            startup.Task,
            () =>
            {
                cleanupOrder.Add("drain");
                return Task.CompletedTask;
            },
            () =>
            {
                cleanupOrder.Add("dispose");
                return ValueTask.CompletedTask;
            });

        Assert.False(cleanup.IsCompleted);
        Assert.Empty(cleanupOrder);

        startup.SetResult();
        await cleanup.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(["drain", "dispose"], cleanupOrder);
    }

    [Fact]
    public async Task HostCleanupStillRunsAfterStartupFailure()
    {
        TaskCompletionSource startup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<string> cleanupOrder = [];

        Task cleanup = Bootstrapper.StopAfterStartupAsync(
            startup.Task,
            () =>
            {
                cleanupOrder.Add("drain");
                return Task.CompletedTask;
            },
            () =>
            {
                cleanupOrder.Add("dispose");
                return ValueTask.CompletedTask;
            });

        startup.SetException(new InvalidOperationException("Startup failed for the test."));
        await cleanup.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(["drain", "dispose"], cleanupOrder);
    }

    [Fact]
    public async Task HostDisposalWaitsForDelayedStartupQuery()
    {
        string directory = Path.Combine(Path.GetTempPath(), "CelloManager.Startup.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        OrdersQueryGate queryGate = new();
        DataModuleConfiguration configuration = new(
            Path.Combine(directory, "spools.db"),
            Path.Combine(directory, "tasks.db"),
            queryGate);
        AppServiceHost host = new(configuration);
        Task startupTask;

        try
        {
            host.Build([]);
            startupTask = host.StartAsync(TestContext.Current.CancellationToken);
            await queryGate.WaitForOrdersQueryAsync().WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

            Task disposalTask = host.DisposeAsync().AsTask();
            Assert.False(disposalTask.IsCompleted);

            queryGate.Release();
            await startupTask.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
            await disposalTask.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

            Assert.True(startupTask.IsCompletedSuccessfully);
        }
        finally
        {
            queryGate.Release();
            await host.DisposeAsync();
            SqliteConnection.ClearAllPools();
            Directory.Delete(directory, recursive: true);
        }
    }

    [AvaloniaFact]
    public void MainContentIsDisabledBeforeWindowIsShown()
    {
        MainWindow window = new();

        Grid? mainContent = window.FindControl<Grid>("MainContentGrid");

        Assert.NotNull(mainContent);
        Assert.False(mainContent.IsEnabled);
    }

    [AvaloniaFact]
    public async Task LoadingDialogRemainsUntilStartupCompletes()
    {
        TaskCompletionSource startup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        MainWindow window = new() { StartupTask = startup.Task };

        try
        {
            window.Show();

            Assert.False(window.MainContentGrid.IsEnabled);
            Assert.NotNull(window.LoadingDialog);
            Assert.True(window.LoadingDialog.IsVisible);

            window.LoadingDialog.Close();
            Assert.True(window.LoadingDialog.IsVisible);

            startup.SetResult();
            await window.LoadingTask.WaitAsync(TimeSpan.FromSeconds(10));

            Assert.Null(window.LoadingDialog);
            Assert.True(window.MainContentGrid.IsEnabled);
        }
        finally
        {
            if (!startup.Task.IsCompleted)
            {
                startup.SetResult();
            }

            await window.LoadingTask.WaitAsync(TimeSpan.FromSeconds(10));
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task StartupFailureIsReportedWithoutEnablingMainContent()
    {
        TaskCompletionSource startup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<Exception> failureHandled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        InvalidOperationException expectedFailure = new("Startup failed for the test.");
        MainWindow window = new()
                               {
                                   StartupTask = startup.Task,
                                   StartupFailureHandler = exception =>
                                                           {
                                                               failureHandled.TrySetResult(exception);
                                                               return Task.CompletedTask;
                                                           },
                               };

        try
        {
            window.Show();
            Assert.NotNull(window.LoadingDialog);
            startup.SetException(expectedFailure);

            await window.LoadingTask.WaitAsync(TimeSpan.FromSeconds(10));

            Assert.Same(expectedFailure, await failureHandled.Task.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.Null(window.LoadingDialog);
            Assert.False(window.MainContentGrid.IsEnabled);
        }
        finally
        {
            if (!startup.Task.IsCompleted)
            {
                startup.SetResult();
            }

            await window.LoadingTask.WaitAsync(TimeSpan.FromSeconds(10));
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task OwnerClosingDuringStartupDoesNotEnableContentAfterStartupCompletes()
    {
        TaskCompletionSource startup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        MainWindow window = new() { StartupTask = startup.Task };

        window.Show();
        Window loadingDialog = Assert.IsAssignableFrom<Window>(window.LoadingDialog);

        window.OnOwnerClosing(window, new System.ComponentModel.CancelEventArgs());
        window.OnOwnerClosed(window, EventArgs.Empty);

        Assert.False(loadingDialog.IsVisible);
        Assert.False(window.MainContentGrid.IsEnabled);

        startup.SetResult();
        await window.LoadingTask.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.False(window.MainContentGrid.IsEnabled);
        Assert.Null(window.LoadingDialog);
    }

    [AvaloniaFact]
    public async Task DelayedOrdersQueryBlocksEditingAndCreatedSpoolPersistsAfterRestart()
    {
        string directory = Path.Combine(Path.GetTempPath(), "CelloManager.Startup.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        OrdersQueryGate queryGate = new();
        DataModuleConfiguration configuration = new(
            Path.Combine(directory, "spools.db"),
            Path.Combine(directory, "tasks.db"),
            queryGate);
        AppServiceHost host = new(configuration);
        Task? startupTask = null;
        MainWindow? window = null;
        MainWindowViewModel? viewModel = null;

        try
        {
            host.Build([]);
            startupTask = host.StartAsync(TestContext.Current.CancellationToken);

            MainWindowProvider windowProvider = host.Activate<MainWindowProvider>();
            window = new MainWindow { StartupTask = startupTask };
            windowProvider.SetMainWindow(window);
            viewModel = host.Activate<MainWindowViewModel>();
            window.ViewModel = viewModel;
            window.Show();

            await queryGate.WaitForOrdersQueryAsync().WaitAsync(TimeSpan.FromSeconds(30));

            Assert.False(window.MainContentGrid.IsEnabled);
            Assert.NotNull(window.LoadingDialog);
            Assert.True(window.LoadingDialog.IsVisible);

            SplitButton editSpools = window.FindControl<SplitButton>("EditSpools")!;
            Assert.False(editSpools.IsEffectivelyEnabled);
            int tabCountBeforeEarlyAttempt = viewModel.Tabs.Count;
            Click(window, editSpools);
            Assert.Equal(tabCountBeforeEarlyAttempt, viewModel.Tabs.Count);

            window.LoadingDialog.Close();
            Assert.True(window.LoadingDialog.IsVisible);

            queryGate.Release();
            await window.LoadingTask.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.True(window.IsEnabled);
            Assert.True(window.MainContentGrid.IsEnabled);
            Assert.Null(window.LoadingDialog);

            const string spoolName = "1StartupTestSpool";
            host.Activate<SpoolManager>().CreateSpool(spoolName, "StartupTest", 0, 0);

            SpoolRepository repository = host.Activate<SpoolRepository>();
            await WaitForAsync(() => repository.SpoolItems.Any(spool => spool.Name.ToString() == spoolName));

            window.Close();
            await viewModel.DisposeAsync();
            viewModel = null;
            await host.Activate<DataOperationManager>().Shutdown();
            await host.DisposeAsync();

            SqliteConnection.ClearAllPools();
            await using AppServiceHost restartedHost = new(configuration with { DatabaseInterceptor = null });
            restartedHost.Build([]);
            await restartedHost.StartAsync().WaitAsync(TimeSpan.FromSeconds(30));

            SpoolRepository restartedRepository = restartedHost.Activate<SpoolRepository>();
            Assert.Contains(restartedRepository.SpoolItems, spool => spool.Name.ToString() == spoolName);

            await restartedHost.Activate<DataOperationManager>().Shutdown();
        }
        finally
        {
            queryGate.Release();

            if (startupTask is not null)
            {
                try
                {
                    await startupTask.WaitAsync(TimeSpan.FromSeconds(30));
                }
                catch
                {
                }
            }

            if (window is not null)
            {
                window.Close();
                try
                {
                    await window.LoadingTask.WaitAsync(TimeSpan.FromSeconds(30));
                }
                catch
                {
                }
            }

            if (viewModel is not null)
            {
                await viewModel.DisposeAsync();
            }

            try
            {
                await host.Activate<DataOperationManager>().Shutdown();
            }
            catch (Exception)
            {
            }

            await host.DisposeAsync();
            SqliteConnection.ClearAllPools();
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void Click(Window window, Control control)
    {
        Point? point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window);
        Assert.NotNull(point);
        window.MouseDown(point.Value, MouseButton.Left);
        window.MouseUp(point.Value, MouseButton.Left);
    }


    private static async Task WaitForAsync(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition())
        {
            if (DateTime.UtcNow >= deadline)
            {
                Assert.Fail("The UI did not reach the expected state before the timeout.");
            }

            await Task.Delay(20);
        }
    }

    private sealed class OrdersQueryGate : DbCommandInterceptor
    {
        private readonly TaskCompletionSource _ordersQueryStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task WaitForOrdersQueryAsync() => _ordersQueryStarted.Task;

        public void Release() => _release.TrySetResult();

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("Orders", StringComparison.OrdinalIgnoreCase))
            {
                _ordersQueryStarted.TrySetResult();
                await _release.Task.WaitAsync(cancellationToken);
            }

            return result;
        }
    }
}
