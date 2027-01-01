// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The buttons of the foil view that belong to the history of the stock.</summary>
public sealed class FoilReturnTests : EditorTestContext
{
    [Fact]
    public void PageLeadsToTheCorrection()
    {
        AddFoils(Foil("50", "Matt"));

        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();

        IElement link = Assert.Single(page.FindAll("a"), link => link.TextContent.Trim() == "Bestand korrigieren");
        Assert.Equal("correction", link.GetAttribute("href"));
    }

    [Theory]
    [InlineData(3, 0, false)]
    [InlineData(3, 1, true)]
    [InlineData(0, 1, true)]
    [InlineData(999, 1, true)]
    [InlineData(1000, 1, false)]
    public void ReturnNeedsConsumptionAndRoomInTheStock(int amount, int consumption, bool expected)
    {
        SpoolData foil = Foil("50", "Matt", amount);
        AddFoils(foil);
        StockHistory.SetConsumption(foil, consumption);

        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();

        AssertReturn(page, "50", expected);
    }

    [Fact]
    public async Task ReturnBooksOneSpoolOfItsFoilWithoutAQuestion()
    {
        SpoolData foil = Foil("50", "Matt", 3);
        AddFoils(foil, Foil("70", "Matt", 3));
        StockHistory.SetConsumption(foil, 2);
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        AssertReturn(page, "50", true);
        AssertReturn(page, "70", false);

        await ReturnButton(page, "50").ClickAsync();

        Assert.Equal(foil.Id, Assert.Single(Spools.Returned).Id);
        Assert.Equal(4, Spools.Spools.Lookup(foil.Id).Value.Amount.Value);
        Assert.Empty(page.FindAll("[role=dialog]"));
    }

    [Fact]
    public void StateFollowsOtherBrowsersAndNewNames()
    {
        SpoolData foil = Foil("50", "Matt");
        AddFoils(foil);
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        AssertReturn(page, "50", false);

        StockHistory.SetConsumption(foil, 1);
        AssertReturn(page, "50", true);
        StockHistory.SetConsumption(foil, 0);
        AssertReturn(page, "50", false);
        StockHistory.SetConsumption(foil, 1);
        StockHistory.History.Clear();
        AssertReturn(page, "50", false);

        SpoolData renamed = Foil("60", "Matt");
        StockHistory.SetConsumption(renamed, 1);
        Spools.Spools.Edit(update =>
                           {
                               update.RemoveKey(foil.Id);
                               update.AddOrUpdate(renamed);
                           });
        AssertReturn(page, "60", true);
    }

    [Theory]
    [InlineData("return")]
    [InlineData("add")]
    [InlineData("remove")]
    public async Task ReturnIsLockedDuringABooking(string booking)
    {
        SpoolData foil = Foil("50", "Matt");
        AddFoils(foil);
        StockHistory.SetConsumption(foil, 1);
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        AssertReturn(page, "50", true);
        Spools.BookingGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Task running = (booking switch
        {
            "add" => page.Find("button[aria-label='Rolle zu 50 hinzufügen']"),
            "remove" => page.Find("button[aria-label='Rolle von 50 entfernen']"),
            _ => ReturnButton(page, "50"),
        }).ClickAsync();
        AssertReturn(page, "50", false);

        Spools.BookingGate.SetResult();
        await running.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        AssertReturn(page, "50", true);
    }

    [Fact]
    public async Task FailedReturnIsReportedAndCanBeRepeated()
    {
        SpoolData foil = Foil("50", "Matt");
        AddFoils(foil);
        StockHistory.SetConsumption(foil, 1);
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        AssertReturn(page, "50", true);
        Spools.BookingError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => ReturnButton(page, "50").ClickAsync());

        Assert.Equal("Server nicht erreichbar", error.Message);
        AssertReturn(page, "50", true);
    }

    private static IElement ReturnButton(IRenderedComponent<FoilsViewer> page, string name)
        => Assert.Single(
            page.FindAll("button"),
            button => button.TextContent.Trim() == "Rückgabe" && (button.GetAttribute("aria-label") ?? string.Empty).Split(' ').Contains(name));

    private static void AssertReturn(IRenderedComponent<FoilsViewer> page, string name, bool isEnabled)
        => page.WaitForAssertion(() => Assert.Equal(isEnabled, !ReturnButton(page, name).HasAttribute("disabled")));
}
