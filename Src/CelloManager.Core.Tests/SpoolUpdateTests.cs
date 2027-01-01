// ReSharper disable All
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

// ReSharper disable AccessToDisposedClosure

namespace CelloManager.Core.Tests;

public sealed class SpoolUpdateTests
{
    private static readonly SpoolData Spool = CreateSpool("50", 2, 5);

    [Fact]
    public Task UpdateOfDeletedSpoolCreatesItAgain() => WithManager(async (manager, repository) =>
                                                                    {
                                                                        await StoreAndDelete(manager, repository);

                                                                        Assert.True(await manager.UpdateSpool(Spool, Spool.Name, Spool.Category, 7, 5));

                                                                        return [CreateSpool("50", 7, 5)];
                                                                    });

    [Fact]
    public Task RenameOfDeletedSpoolCreatesItUnderTheNewName() => WithManager(async (manager, repository) =>
                                                                              {
                                                                                  await StoreAndDelete(manager, repository);

                                                                                  Assert.True(await manager.UpdateSpool(Spool, "60", Spool.Category, 7, 5));

                                                                                  return [CreateSpool("60", 7, 5)];
                                                                              });

    [Fact]
    public Task RenameOfDeletedSpoolToExistingNameIsRejected() => WithManager(async (manager, repository) =>
                                                                              {
                                                                                  SpoolData existing = CreateSpool("60", 1, 3);
                                                                                  await repository.UpdateSpool(existing);
                                                                                  await StoreAndDelete(manager, repository);

                                                                                  Assert.False(await manager.UpdateSpool(Spool, "60", Spool.Category, 7, 5));

                                                                                  return [existing];
                                                                              });

    [Fact]
    public Task RenameOfExistingSpoolReplacesIt() => WithManager(async (manager, repository) =>
                                                                 {
                                                                     await repository.UpdateSpool(Spool);

                                                                     Assert.True(await manager.UpdateSpool(Spool, "60", Spool.Category, 7, 5));

                                                                     return [CreateSpool("60", 7, 5)];
                                                                 });

    [Fact]
    public Task UpdateWithoutNeedAmountStoresNotSet() => WithManager(async (manager, repository) =>
                                                                     {
                                                                         await repository.UpdateSpool(Spool);

                                                                         Assert.True(await manager.UpdateSpool(Spool, Spool.Name, Spool.Category, 7, 0));

                                                                         return [Spool with { Amount = 7, NeedAmount = SpoolAmount.NotSet }];
                                                                     });

    [Fact]
    public Task StaleUpdateKeepsInterimBookings() => WithManager(async (manager, repository) =>
                                                                 {
                                                                     await repository.UpdateSpool(Spool);

                                                                     await manager.RunIncrement(Spool);

                                                                     Assert.True(await manager.UpdateSpool(Spool, Spool.Name, Spool.Category, 7, 5));

                                                                     return [CreateSpool("50", 8, 5)];
                                                                 });

    [Fact]
    public Task StaleRenameKeepsInterimBookings() => WithManager(async (manager, repository) =>
                                                                 {
                                                                     await repository.UpdateSpool(Spool);

                                                                     await manager.RunIncrement(Spool);

                                                                     Assert.True(await manager.UpdateSpool(Spool, "60", Spool.Category, 7, 5));

                                                                     return [CreateSpool("60", 8, 5)];
                                                                 });

    [Fact]
    public Task StaleUpdateDoesNotStoreNegativeAmount() => WithManager(async (manager, repository) =>
                                                                       {
                                                                           await repository.UpdateSpool(Spool);

                                                                           await manager.RunDecrement(Spool);

                                                                           Assert.True(await manager.UpdateSpool(Spool, Spool.Name, Spool.Category, 0, 5));

                                                                           return [CreateSpool("50", 0, 5)];
                                                                       });

    [Fact]
    public Task IncrementUsesAmountOfQueuedWrite() => WithManager(async (manager, repository) =>
                                                                  {
                                                                      await repository.UpdateSpool(Spool);

                                                                      await RunBehindGate(repository, async () => { await manager.UpdateSpool(Spool, Spool.Name, Spool.Category, 5, 5).ConfigureAwait(false); }, async () => { await manager.RunIncrement(Spool).ConfigureAwait(false); });

                                                                      return [CreateSpool("50", 6, 5)];
                                                                  });

    [Fact]
    public Task CreateDoesNotOverwriteQueuedSpool() => WithManager(async (manager, repository) =>
                                                                   {
                                                                       Task<bool>? creation = null;

                                                                       await RunBehindGate(
                                                                           repository,
                                                                           () => repository.UpdateSpool(Spool),
                                                                           () => creation = manager.CreateSpool(Spool.Name, Spool.Category, 9, 5));

                                                                       Assert.False(await creation!);
                                                                       return [Spool];
                                                                   });

    // Starts both operations in order while the mutation gate is held, so that the second one is queued behind the first.
    private static async Task RunBehindGate(SpoolRepository repository, Func<Task> first, Func<Task> second)
    {
        using ManualResetEventSlim release = new();
        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task holder = Task.Run(() => repository.TryAddOrder((_, _) =>
                                                            {
                                                                entered.SetResult();
                                                                release.Wait(TimeSpan.FromSeconds(10));
                                                                return null;
                                                            }));
        await entered.Task;

        Task firstTask = first();
        Task secondTask = second();
        release.Set();

        await Task.WhenAll(holder, firstTask, secondTask).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    }

    private static SpoolData CreateSpool(string name, int amount, int needAmount)
        => SpoolData.New(name, "Matt", amount, needAmount);

    private static async Task StoreAndDelete(SpoolManager manager, SpoolRepository repository)
    {
        await repository.UpdateSpool(Spool);
        Assert.True(await manager.Delete(Spool.Id));
    }

    // The callback returns the expected spools, which must match the cache and a repository reloaded from the database.
    private static async Task WithManager(Func<SpoolManager, SpoolRepository, Task<SpoolData[]>> test)
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using ServiceProvider services = new ServiceCollection()
                                              .AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection))
                                              .BuildServiceProvider();
        DataOperationManager operations = new(NullLogger<DataOperationManager>.Instance, services.GetRequiredService<IServiceScopeFactory>());
        try
        {
            using SpoolRepository repository = CreateRepository(operations);
            await repository.Init();
            SpoolManager manager = new(repository, new FixedStockHistory(), new ImportFileResolver(), NullLogger<SpoolManager>.Instance);

            SpoolData[] expected = await test(manager, repository);

            Assert.Equal(expected, repository.SpoolItems);
            using SpoolRepository reloaded = CreateRepository(operations);
            await reloaded.Init();
            Assert.Equal(expected, reloaded.SpoolItems);
        }
        finally
        {
            await operations.Shutdown();
        }
    }

    private static SpoolRepository CreateRepository(DataOperationManager operations)
        => new(new ErrorDispatcher(NullLoggerFactory.Instance), operations, NullLogger<SpoolRepository>.Instance);
}