// ReSharper disable All

using System.Reactive.Linq;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.Core.Tests.StockHistory;

/// <summary>The stored time within which a booking can be taken back.</summary>
public sealed class UndoSettingsTests
{
    [Fact]
    public async Task FiveMinutesApplyUntilAnotherValueIsSaved()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        Assert.Equal(new UndoSettings(5), await Current(fixture));

        foreach (int minutes in new[] { 0, 60, 1 })
        {
            Assert.Null(await fixture.History.SaveSettings(new UndoSettings(minutes)));
            Assert.Equal(new UndoSettings(minutes), await Current(fixture));
        }

        await fixture.Restart();
        Assert.Equal(new UndoSettings(1), await Current(fixture));
        Assert.DoesNotContain(LogLevel.Warning, fixture.Logger.Levels);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(61)]
    public async Task InvalidTimeIsRejectedAndChangesNothing(int minutes)
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        Assert.Null(await fixture.History.SaveSettings(new UndoSettings(7)));

        ErrorMessage? error = await fixture.History.SaveSettings(new UndoSettings(minutes));

        Assert.False(string.IsNullOrWhiteSpace(error?.Message));
        Assert.Equal(new UndoSettings(7), await Current(fixture));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{"Minutes":61}""")]
    [InlineData("""{"Minutes":-1}""")]
    [InlineData("""{"Minutes":"x"}""")]
    public async Task UnusableValueFallsBackToFiveMinutesWithAWarning(string value)
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        Assert.Null(await fixture.History.SaveSettings(new UndoSettings(7)));
        await fixture.Execute($"UPDATE Options SET Value = '{value}'");
        await fixture.Restart();

        Assert.Equal(new UndoSettings(5), await Current(fixture));
        Assert.Contains(LogLevel.Warning, fixture.Logger.Levels);

        Assert.Null(await fixture.History.SaveSettings(new UndoSettings(3)));
        Assert.Equal(new UndoSettings(3), await Current(fixture));
    }

    private static async Task<UndoSettings> Current(StockHistoryFixture fixture)
        => await fixture.History.Settings.FirstAsync().Timeout(StockHistoryFixture.Limit);
}
