// ReSharper disable All
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

// ReSharper disable AccessToDisposedClosure

namespace CelloManager.Core.Tests;

public sealed class SpoolDeletionLogTests
{
    private const string Removed = "Spool removed from the inventory cache";

    [Fact]
    public async Task OnlyAnActualDeletionIsLogged()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using ServiceProvider services = new ServiceCollection()
                                              .AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection))
                                              .BuildServiceProvider();
        DataOperationManager operations = new(NullLogger<DataOperationManager>.Instance, services.GetRequiredService<IServiceScopeFactory>());
        try
        {
            using SpoolRepository repository = new(new ErrorDispatcher(NullLoggerFactory.Instance), operations, NullLogger<SpoolRepository>.Instance);
            await repository.Init();
            MessageLogger logger = new();
            SpoolManager manager = new(repository, new FixedStockHistory(), new ImportFileResolver(), logger);
            SpoolData spool = SpoolData.New("50", "Matt", 2, 5);

            Assert.False(await manager.Delete(spool.Id));
            Assert.DoesNotContain(Removed, logger.Messages);

            await repository.UpdateSpool(spool);
            Assert.True(await manager.Delete(spool.Id));
            Assert.Single(logger.Messages, Removed);

            Assert.False(await manager.Delete(spool.Id));
            Assert.Single(logger.Messages, Removed);
        }
        finally
        {
            await operations.Shutdown();
        }
    }

    private sealed class MessageLogger : ILogger<SpoolManager>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Messages.Add(formatter(state, exception));
    }
}