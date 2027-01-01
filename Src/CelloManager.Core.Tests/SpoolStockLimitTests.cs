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

public sealed class SpoolStockLimitTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(999, 1000)]
    [InlineData(1000, 1000)]
    [InlineData(1200, 1200)]
    [InlineData(32766, 32766)]
    public Task IncrementStopsAtTheLimit(int amount, int expected) => WithManager(async (manager, repository) =>
                                                                                  {
                                                                                      await repository.UpdateSpool(CreateSpool(amount));

                                                                                      await manager.RunIncrement(CreateSpool(amount));

                                                                                      return [CreateSpool(expected)];
                                                                                  });

    [Theory]
    [InlineData(1200, 1199)]
    [InlineData(1, 0)]
    [InlineData(0, 0)]
    public Task DecrementStopsAtZero(int amount, int expected) => WithManager(async (manager, repository) =>
                                                                              {
                                                                                  await repository.UpdateSpool(CreateSpool(amount));

                                                                                  await manager.RunDecrement(CreateSpool(amount));

                                                                                  return [CreateSpool(expected)];
                                                                              });

    private static SpoolData CreateSpool(int amount) => SpoolData.New("50", "Matt", amount, 5);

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