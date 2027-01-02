// ReSharper disable All

using System.Reactive.Linq;
using CelloManager.Core.Logic.Foil;
using CelloManager.Core.Logic.Jobs;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Jobs;
using Xunit;

namespace CelloManager.Core.Tests.Jobs;

/// <summary>The stored surcharge for waste and the lengths of the rolls, from which every browser calculates the consumption.</summary>
public sealed class JobConsumptionTests
{
    [Fact]
    public async Task SurchargeStartsWithZeroAndSurvivesARestart()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Assert.Equal(new ConsumptionSettings(0), await ReadSettings(fixture));

        Assert.Null(await fixture.Manager.SaveConsumption(new ConsumptionSettings(2.5m)));
        Assert.Equal(new ConsumptionSettings(2.5m), await ReadSettings(fixture));
        await fixture.Restart();

        Assert.Equal(new ConsumptionSettings(2.5m), await ReadSettings(fixture));
    }

    [Fact]
    public async Task EveryChangeOfTheSurchargeIsSentOnce()
    {
        await using JobFixture fixture = await JobFixture.Create();
        List<decimal> received = [];
        using IDisposable subscription = fixture.Manager.Consumption.Subscribe(settings => received.Add(settings.WastePercent));

        await fixture.Manager.SaveConsumption(new ConsumptionSettings(5));
        await fixture.Manager.SaveConsumption(new ConsumptionSettings(5.0m));
        await fixture.Manager.SaveConsumption(new ConsumptionSettings(100));

        Assert.True(SpinWait.SpinUntil(() => received.Count >= 3, JobFixture.Limit));
        Assert.Equal([0, 5, 100], received);
    }

    [Fact]
    public async Task InvalidSurchargeIsRejectedAndTheOldOneStays()
    {
        await using JobFixture fixture = await JobFixture.Create();
        await fixture.Manager.SaveConsumption(new ConsumptionSettings(5));

        Assert.Equal("Der Wert muss zwischen 0 und 100 liegen.", (await fixture.Manager.SaveConsumption(new ConsumptionSettings(-1)))?.Message);
        Assert.Equal("Der Wert muss zwischen 0 und 100 liegen.", (await fixture.Manager.SaveConsumption(new ConsumptionSettings(decimal.MaxValue)))?.Message);
        Assert.Equal("Es ist höchstens eine Nachkommastelle erlaubt.", (await fixture.Manager.SaveConsumption(new ConsumptionSettings(5.55m)))?.Message);

        Assert.Equal(new ConsumptionSettings(5), await ReadSettings(fixture));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"WastePercent":"viel"}""")]
    [InlineData("""{"WastePercent":1e99}""")]
    [InlineData("""{"WastePercent":101}""")]
    [InlineData("""{"WastePercent":-1}""")]
    [InlineData("""{"WastePercent":2.55}""")]
    public async Task UnusableSurchargeCountsAsZeroAndIsLogged(string stored)
    {
        await using JobFixture fixture = await JobFixture.Create();
        string id = OptionEntry.CreateId(JobConsumptionStore.OptionKey).Value.ToString("D");
        await fixture.Execute($"INSERT INTO Options (Id, Value, VerifyData) VALUES ('{id}', '{stored}', '{typeof(ConsumptionSettings).FullName}')");
        await fixture.Restart();

        Assert.Equal(new ConsumptionSettings(0), await ReadSettings(fixture));
        Assert.Contains(fixture.Log, entry => entry.StartsWith("Warning", StringComparison.Ordinal) && entry.Contains("surcharge for waste", StringComparison.Ordinal));

        Assert.Null(await fixture.Manager.SaveConsumption(new ConsumptionSettings(3)));
        Assert.Equal(new ConsumptionSettings(3), await ReadSettings(fixture));
    }

    /// <summary>A browser must be able to tell "no lengths" from "still loading".</summary>
    [Fact]
    public async Task RollLengthsStartWithAnEmptyListAndSurviveARestart()
    {
        await using JobFixture fixture = await JobFixture.Create();
        Assert.Empty((await ReadLengths(fixture)).Entries);

        await fixture.Repository.UpdatePrice(PriceDefinition.New("Matt", 0, 3000));
        Assert.Equal([new RollLength(SpoolCategory.From("Matt"), 3000)], (await ReadLengths(fixture)).Entries);
        await fixture.Restart();

        Assert.Equal([new RollLength(SpoolCategory.From("Matt"), 3000)], (await ReadLengths(fixture)).Entries);
    }

    [Fact]
    public async Task OnlyChangedLengthsAreSent()
    {
        await using JobFixture fixture = await JobFixture.Create();
        List<string> received = [];
        using IDisposable subscription = new SpoolPriceManager(fixture.Repository).RollLengths.Subscribe(list => received.Add(string.Join(',', list.Entries.Select(entry => $"{entry.Category.Value}={entry.Meters:0}"))));

        await fixture.Repository.UpdatePrice(PriceDefinition.New("Matt", 1, 3000));
        Assert.True(SpinWait.SpinUntil(() => received.Count >= 2, JobFixture.Limit));
        await fixture.Repository.UpdatePrice(PriceDefinition.New("Matt", 2, 3000));
        await fixture.Repository.UpdatePrice(PriceDefinition.New("Glanz", 2, SpoolLenght.NotSet));
        await fixture.Repository.UpdatePrice(PriceDefinition.New("Glanz", 2, 1000));
        Assert.True(SpinWait.SpinUntil(() => received.Count >= 3, JobFixture.Limit));
        await fixture.Repository.UpdatePrice(PriceDefinition.New("Matt", 2, 2000));
        Assert.True(SpinWait.SpinUntil(() => received.Count >= 4, JobFixture.Limit));

        Assert.Equal(["", "Matt=3000", "Glanz=1000,Matt=3000", "Glanz=1000,Matt=2000"], received);
    }

    private static async Task<ConsumptionSettings> ReadSettings(JobFixture fixture) => await fixture.Manager.Consumption.FirstAsync().Timeout(JobFixture.Limit);

    private static async Task<RollLengthList> ReadLengths(JobFixture fixture) => await new SpoolPriceManager(fixture.Repository).RollLengths.FirstAsync().Timeout(JobFixture.Limit);
}
