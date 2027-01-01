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

/// <summary>Covers the export and import of foils together with prices.</summary>
public sealed class InventoryTransferTests
{
    private const string Foil = """{"Name":"50","Category":"Matt","Amount":2,"NeedAmount":3}""";
    private const string Price = """{"Name":"Matt","Price":3.5,"Lenght":10}""";

    [Fact]
    public Task ExportWithPricesCanBeImportedIntoAnEmptyDatabase()
        => WithManager(async (source, sourceRepository) =>
                       {
                           SpoolData[] foils = [SpoolData.New("50", "Matt", 2, SpoolAmount.NotSet), SpoolData.New("60,5 A", "Glänzend", 0, 4)];
                           PriceDefinition[] prices = [PriceDefinition.New("Glänzend", 0, 0.5), PriceDefinition.New("Matt", 3.75, 10)];
                           foreach (SpoolData foil in foils)
                           {
                               await sourceRepository.UpdateSpool(foil);
                           }

                           foreach (PriceDefinition price in prices)
                           {
                               await sourceRepository.UpdatePrice(price);
                           }

                           string json = await Export(source);

                           await WithManager(async (target, targetRepository) =>
                                             {
                                                 Assert.Null(await target.ImportFromJson(json));

                                                 Assert.Equal(foils, targetRepository.SpoolItems.OrderBy(foil => foil.Name.Value, StringComparer.Ordinal));
                                                 Assert.Equal(prices, targetRepository.PriceItems.OrderBy(price => price.Name.Value, StringComparer.Ordinal));
                                             });
                       });

    [Fact]
    public Task UnsetPriceValuesSurviveTheRoundTrip()
        => WithManager(async (manager, repository) =>
                       {
                           PriceDefinition unset = PriceDefinition.New("Matt", SpoolPrice.NotSet, SpoolLenght.NotSet);
                           await repository.UpdatePrice(unset);
                           string json = await Export(manager);
                           await repository.UpdatePrice(PriceDefinition.New("Matt", 1, 1));

                           Assert.Null(await manager.ImportFromJson(json));

                           Assert.Equal(unset, Assert.Single(repository.PriceItems));
                       });

    [Fact]
    public Task ImportUpdatesAndAddsButDeletesNothing()
        => WithManager(async (manager, repository) =>
                       {
                           await repository.UpdateSpool(SpoolData.New("50", "Matt", 9, 9));
                           await repository.UpdateSpool(SpoolData.New("70", "Klar", 1, 1));
                           await repository.UpdatePrice(PriceDefinition.New("Matt", 1, 1));
                           await repository.UpdatePrice(PriceDefinition.New("Klar", 2, 2));

                           Assert.Null(await manager.ImportFromJson($$"""{"Spools":[{{Foil}},{"Name":"60","Category":"Glanz","Amount":1,"NeedAmount":-1}],"Prices":[{{Price}}]}"""));

                           Assert.Equal(
                               [SpoolData.New("50", "Matt", 2, 3), SpoolData.New("60", "Glanz", 1, SpoolAmount.NotSet), SpoolData.New("70", "Klar", 1, 1)],
                               repository.SpoolItems.OrderBy(foil => foil.Name.Value, StringComparer.Ordinal));
                           Assert.Equal(
                               [PriceDefinition.New("Klar", 2, 2), PriceDefinition.New("Matt", 3.5, 10)],
                               repository.PriceItems.OrderBy(price => price.Name.Value, StringComparer.Ordinal));
                       });

    [Theory]
    [InlineData($$"""{"spools":[{{Foil}}],"PRICES":[{"name":"Matt","PRICE":3.5,"lenght":10}]}""", 1, 1)]
    [InlineData($$"""{"Spools":[{{Foil}}]}""", 1, 0)]
    [InlineData($$"""{"Prices":[{{Price}}]}""", 0, 1)]
    [InlineData($$"""{"Spools":[],"Prices":[{{Price}}]}""", 0, 1)]
    [InlineData($$"""[{{Foil}}]""", 1, 0)]
    public Task OneSectionOrTheOldFormatIsEnough(string json, int foils, int prices)
        => WithManager(async (manager, repository) =>
                       {
                           Assert.Null(await manager.ImportFromJson(json));

                           Assert.Equal((foils, prices), (repository.SpoolItems.Count(), repository.PriceItems.Count()));
                       });

    [Theory]
    [InlineData("""{"Price":1,"Lenght":1}""", "Name")]
    [InlineData("""{"Name":" ","Price":1,"Lenght":1}""", "Name")]
    [InlineData("""{"Name":"--","Price":1,"Lenght":1}""", "Name")]
    [InlineData("""{"Name":"Glanz","Lenght":1}""", "Price")]
    [InlineData("""{"Name":"Glanz","Price":"1","Lenght":1}""", "Price")]
    [InlineData("""{"Name":"Glanz","Price":-0.5,"Lenght":1}""", "Price")]
    [InlineData("""{"Name":"Glanz","Price":2147483647,"Lenght":1}""", "Price")]
    [InlineData("""{"Name":"Glanz","Price":1e999,"Lenght":1}""", "Price")]
    [InlineData("""{"Name":"Glanz","Price":1}""", "Lenght")]
    [InlineData("""{"Name":"Glanz","Price":1,"Lenght":0}""", "Lenght")]
    [InlineData("""{"Name":"Glanz","Price":1,"Lenght":32767}""", "Lenght")]
    public Task InvalidPriceIsReportedAndNothingIsImported(string price, string field)
        => WithManager(async (manager, repository) =>
                       {
                           ErrorMessage? error = await manager.ImportFromJson($$"""{"Spools":[{{Foil}}],"Prices":[{{Price}},{{price}}]}""");

                           Assert.NotNull(error);
                           Assert.Contains($"Preis 2: {field} ", error.Message, StringComparison.Ordinal);
                           Assert.Empty(repository.SpoolItems);
                           Assert.Empty(repository.PriceItems);
                       });

    [Fact]
    public Task InvalidFoilRejectsThePricesAsWell()
        => WithManager(async (manager, repository) =>
                       {
                           ErrorMessage? error = await manager.ImportFromJson($$"""{"Prices":[{{Price}}],"Spools":[{{Foil}},{"Name":"51"}]}""");

                           Assert.Contains("Datensatz 2: Category ", error?.Message, StringComparison.Ordinal);
                           Assert.Empty(repository.PriceItems);
                       });

    [Theory]
    [InlineData("""{"Spools":[],"Prices":[]}""")]
    [InlineData("""{"Spools":{},"Prices":[]}""")]
    [InlineData($$"""{"Spools":[{{Foil}}],"Prices":{} }""")]
    [InlineData($$"""{"Spools":[{{Foil}}],"Prices":[null]}""")]
    [InlineData("""{"Other":[]}""")]
    public Task UnusableDocumentIsReported(string json)
        => WithManager(async (manager, repository) =>
                       {
                           ErrorMessage? error = await manager.ImportFromJson(json);

                           Assert.Equal("Import", error?.Name);
                           Assert.Empty(repository.SpoolItems);
                       });

    [Theory]
    [InlineData("[")]
    [InlineData("{ kein JSON }")]
    public Task InvalidJsonIsExplainedInGerman(string json)
        => WithManager(async (manager, _) =>
                       {
                           ErrorMessage? error = await manager.ImportFromJson(json);

                           Assert.Equal("Import", error?.Name);
                           Assert.Contains("kein gültiges JSON", error?.Message, StringComparison.Ordinal);
                       });

    private static async Task<string> Export(SpoolManager manager)
        => await manager.ExportToJson() is string json ? json : throw new InvalidOperationException("The export failed.");

    private static async Task WithManager(Func<SpoolManager, SpoolRepository, Task> test)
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
            await test(new SpoolManager(repository, new FixedStockHistory(), new ImportFileResolver(), NullLogger<SpoolManager>.Instance), repository);
        }
        finally
        {
            await operations.Shutdown();
        }
    }
}
