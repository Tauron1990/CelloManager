// ReSharper disable All
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests;

public sealed class JsonImportValidationTests
{
    private const string Valid = """{"Name":"50","Category":"Matt","Amount":2,"NeedAmount":3}""";

    [Theory]
    [InlineData("""{"name":"50","category":"Matt","amount":2,"needAmount":3}""")]
    [InlineData("""{"NAME":"50","CATEGORY":"Matt","AMOUNT":2,"NEEDAMOUNT":3}""")]
    [InlineData("""{"name":"50","category":"Matt","Amount":2,"NeedAmount":3}""")]
    public Task FieldNamesIgnoreCase(string record) => WithManager(async (manager, repository) =>
                                                                   {
                                                                       Assert.Null(await manager.ImportFromJson($"[{record}]"));

                                                                       SpoolData spool = Assert.Single(repository.SpoolItems);
                                                                       Assert.Equal(SpoolData.New("50", "Matt", 2, 3), spool);
                                                                   });

    [Theory]
    [InlineData("""{"Name":"51","Category":"Matt","Amount":2,"NeedAmount":-5}""", "NeedAmount")]
    [InlineData("""{"Name":"51","Category":"Matt","Amount":2,"NeedAmount":-2}""", "NeedAmount")]
    [InlineData("""{"Name":"51","Category":"Matt","Amount":2,"NeedAmount":32767}""", "NeedAmount")]
    [InlineData("""{"Name":"51","Category":"Matt","Amount":2,"NeedAmount":"3"}""", "NeedAmount")]
    [InlineData("""{"Name":"51","Category":"Matt","Amount":2}""", "NeedAmount")]
    [InlineData("""{"Name":"51","Category":"Matt","Amount":-5,"NeedAmount":3}""", "Amount")]
    [InlineData("""{"Name":"51","Category":"Matt","Amount":2.5,"NeedAmount":3}""", "Amount")]
    [InlineData("""{"Name":"51","Category":"Matt","NeedAmount":3}""", "Amount")]
    [InlineData("""{"Name":" ","Category":"Matt","Amount":2,"NeedAmount":3}""", "Name")]
    [InlineData("""{"Category":"Matt","Amount":2,"NeedAmount":3}""", "Name")]
    [InlineData("""{"Name":"51","Category":null,"Amount":2,"NeedAmount":3}""", "Category")]
    [InlineData("""{"Name":"A51","Category":"Matt","Amount":2,"NeedAmount":3}""", "Name")]
    [InlineData("""{"Name":"51","Category":"--","Amount":2,"NeedAmount":3}""", "Category")]
    public Task InvalidRecordIsReportedAndNothingIsImported(string record, string field) => WithManager(async (manager, repository) =>
                                                                                                        {
                                                                                                            ErrorMessage? error = await manager.ImportFromJson($"[{Valid},{record}]");

                                                                                                            Assert.NotNull(error);
                                                                                                            Assert.Contains($"Datensatz 2: {field} ", error.Message, StringComparison.Ordinal);
                                                                                                            Assert.Empty(repository.SpoolItems);
                                                                                                        });

    [Theory]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData(Valid)]
    [InlineData("[null]")]
    [InlineData("[1]")]
    public Task DocumentWithoutRecordsIsReported(string json) => WithManager(async (manager, repository) =>
                                                                             {
                                                                                 ErrorMessage? error = await manager.ImportFromJson(json);

                                                                                 Assert.Equal("Import", error?.Name);
                                                                                 Assert.Empty(repository.SpoolItems);
                                                                             });

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(32766)]
    public Task BoundaryNeedAmountsAreAccepted(int needAmount) => WithManager(async (manager, repository) =>
                                                                              {
                                                                                  Assert.Null(await manager.ImportFromJson($$"""[{"Name":"50","Category":"Matt","Amount":2,"NeedAmount":{{needAmount}}}]"""));

                                                                                  Assert.Equal(needAmount, Assert.Single(repository.SpoolItems).NeedAmount.Value);
                                                                              });

    [Fact]
    public Task ExportCanBeImportedAgain() => WithManager(async (manager, repository) =>
                                                          {
                                                              SpoolData[] expected = [SpoolData.New("50", "Matt", 2, SpoolAmount.NotSet), SpoolData.New("60", "Glanz", 0, 4)];
                                                              foreach (SpoolData spool in expected)
                                                              {
                                                                  await repository.UpdateSpool(spool);
                                                              }

                                                              string json = await manager.ExportToJson() is string text ? text : string.Empty;
                                                              await repository.UpdateSpool(expected[0] with { Amount = 9 });
                                                              await manager.Delete(expected[1].Id);

                                                              Assert.Null(await manager.ImportFromJson(json));
                                                              Assert.Equal(expected, repository.SpoolItems.OrderBy(spool => spool.Name.Value, StringComparer.Ordinal));
                                                          });

    private static async Task WithManager(Func<SpoolManager, SpoolRepository, Task> test)
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using ServiceProvider services = new ServiceCollection()
                                               // ReSharper disable once AccessToDisposedClosure
                                              .AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection))
                                              .BuildServiceProvider();
        DataOperationManager operations = new(NullLogger<DataOperationManager>.Instance, services.GetRequiredService<IServiceScopeFactory>());
        try
        {
            using SpoolRepository repository = new(new ErrorDispatcher(NullLoggerFactory.Instance), operations, NullLogger<SpoolRepository>.Instance);
            await repository.Init();
            SpoolManager manager = new(repository, new FixedStockHistory(), new ImportFileResolver(), NullLogger<SpoolManager>.Instance);
            await test(manager, repository);
        }
        finally
        {
            await operations.Shutdown();
        }
    }
}