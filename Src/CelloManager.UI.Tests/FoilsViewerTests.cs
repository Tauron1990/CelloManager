// ReSharper disable All
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Components.Foil;
using CelloManager.UI.Pages;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using Flare.Components;
using Flare.Extensions;
using Flare.Theme.MaterialDesign3Expressive;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

public sealed class FoilsViewerTests : BunitContext
{
    private const string AddButton = "button[aria-label='Rolle zu 50 hinzufügen']";
    private const string RemoveButton = "button[aria-label='Rolle von 50 entfernen']";

    private readonly FakeSpoolManager _manager = new();
    private readonly FakeOrderManager _orders = new();
    private readonly FakeOrderMailManager _mails = new();
    private readonly FakeStockHistoryManager _stockHistory = new();

    public FoilsViewerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddFlare(options => options.DefaultTheme = new MaterialDesign3ExpressiveTheme());
        Services.AddSingleton<ErrorDispatcher>();
        Services.AddSingleton<ISpoolManager>(_manager);
        Services.AddSingleton<IOrderManager>(_orders);
        Services.AddSingleton<IOrderMailManager>(_mails);
        Services.AddSingleton<IStockHistoryManager>(_stockHistory);
        Services.AddSingleton<IDocumentManager>(new FakeDocumentManager());
        CelloManagerUI.Register(Services);
    }

    [Fact]
    public void ShowsHintWithoutFoils()
    {
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();

        Assert.Contains("Keine Folien vorhanden", page.Markup, StringComparison.Ordinal);
        Assert.Empty(page.FindComponents<FlareCard>());
        Assert.Equal("editor", page.Find("a").GetAttribute("href"));
    }

    [Fact]
    public void ShowsOneSortedTabPerCategory()
    {
        AddFoils(Foil("50", "Matt"), Foil("60", "Glanz"), Foil("70", "Matt"));

        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();

        Assert.Equal(["Glanz", "Matt"], page.FindAll("[role=tab]").Select(tab => tab.TextContent.Trim()));
    }

    [Fact]
    public void ShowsOnlyTheFoilsOfTheSelectedCategory()
    {
        AddFoils(Foil("50", "Matt"), Foil("60", "Glanz"), Foil("70", "Matt"));
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();

        Assert.Contains("60", Assert.Single(Cards(page)), StringComparison.Ordinal);

        Tab(page, "Matt").Click();

        page.WaitForAssertion(() => Assert.Collection(
                                  Cards(page),
                                  card => Assert.Contains("70", card, StringComparison.Ordinal),
                                  card => Assert.Contains("50", card, StringComparison.Ordinal)));
    }

    [Fact]
    public void CentersTheCardsWithoutStretchingThem()
    {
        AddFoils(Foil("50", "Matt"), Foil("70", "Matt"));

        FlareStack stack = Assert.Single(Render<FoilsViewer>().FindComponents<FlareStack>(), stack => stack.HasComponent<FoilCard>()).Instance;

        Assert.True(stack.Row);
        Assert.True(stack.Wrap);
        Assert.False(stack.StretchItems);
        Assert.Equal(FlareJustifyContent.Center, stack.Justify);
    }

    [Theory]
    [InlineData(5, "Benötigt: 5")]
    [InlineData(-1, "Benötigt: –")]
    public void ShowsNameAmountAndNeededAmount(int needAmount, string expected)
    {
        AddFoils(Foil("50", "Matt", 3, needAmount == -1 ? SpoolAmount.NotSet : needAmount));

        string card = Assert.Single(Cards(Render<FoilsViewer>()));

        Assert.Contains("50", card, StringComparison.Ordinal);
        Assert.Contains("Anzahl: 3", card, StringComparison.Ordinal);
        Assert.Contains(expected, card, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, true, false)]
    [InlineData(1, true, true)]
    [InlineData(999, true, true)]
    [InlineData(1000, false, true)]
    [InlineData(1200, false, true)]
    public void ButtonsRespectTheLimits(int amount, bool canAdd, bool canRemove)
    {
        AddFoils(Foil("50", "Matt", amount));

        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();

        page.WaitForAssertion(() => AssertButtons(page, canAdd, canRemove));
    }

    [Fact]
    public void AddingUpToTheLimitUpdatesTheCard()
    {
        AddFoils(Foil("50", "Matt", 999));
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();

        page.Find(AddButton).Click();

        page.WaitForAssertion(() =>
                              {
                                  Assert.Contains("Anzahl: 1000", Assert.Single(Cards(page)), StringComparison.Ordinal);
                                  AssertButtons(page, false, true);
                              });
    }

    [Fact]
    public void RemovingTheLastSpoolUpdatesTheCard()
    {
        AddFoils(Foil("50", "Matt", 1));
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();

        page.Find(RemoveButton).Click();

        page.WaitForAssertion(() =>
                              {
                                  Assert.Contains("Anzahl: 0", Assert.Single(Cards(page)), StringComparison.Ordinal);
                                  AssertButtons(page, true, false);
                              });
    }

    [Fact]
    public async Task FailedBookingIsReportedAndCanBeRepeated()
    {
        AddFoils(Foil("50", "Matt"));
        TaskCompletionSource<ErrorMessage> reported = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = Services.GetRequiredService<ErrorDispatcher>().Errors.Subscribe(error => reported.TrySetResult(error));
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        _manager.BookingError = new HttpRequestException("Server nicht erreichbar");

        await page.Find(AddButton).ClickAsync();

        ErrorMessage message = await reported.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal("Server nicht erreichbar", message.Message);

        _manager.BookingError = null;
        page.WaitForAssertion(() => AssertButtons(page, true, true));
        await page.Find(AddButton).ClickAsync();
        page.WaitForAssertion(() => Assert.Contains("Anzahl: 4", Assert.Single(Cards(page)), StringComparison.Ordinal));
    }

    [Fact]
    public void ChangesFromOtherClientsAreShown()
    {
        AddFoils(Foil("50", "Matt"));
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();

        AddFoils(Foil("50", "Matt", 1000, 8), Foil("60", "Glanz"));

        page.WaitForAssertion(() =>
                              {
                                  Assert.Equal(2, page.FindAll("[role=tab]").Count);
                                  string card = Assert.Single(Cards(page));
                                  Assert.Contains("Anzahl: 1000", card, StringComparison.Ordinal);
                                  Assert.Contains("Benötigt: 8", card, StringComparison.Ordinal);
                                  AssertButtons(page, false, true);
                              });
    }

    [Fact]
    public void SelectedCategorySurvivesAReconnect()
    {
        SpoolData[] foils = [Foil("50", "Matt"), Foil("60", "Glanz")];
        AddFoils(foils);
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        Tab(page, "Matt").Click();

        _manager.Spools.Clear();
        page.WaitForAssertion(() => Assert.Contains("Keine Folien vorhanden", page.Markup, StringComparison.Ordinal));
        AddFoils(foils);

        page.WaitForAssertion(() => Assert.Contains("50", Assert.Single(Cards(page)), StringComparison.Ordinal));
    }

    [Fact]
    public void RemovingTheSelectedCategoryShowsAnotherOne()
    {
        SpoolData matt = Foil("50", "Matt");
        AddFoils(matt, Foil("60", "Glanz"));
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        Tab(page, "Matt").Click();

        _manager.Spools.Remove(matt.Id);

        page.WaitForAssertion(() => Assert.Contains("60", Assert.Single(Cards(page)), StringComparison.Ordinal));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _manager.Dispose();
        _orders.Dispose();
        _mails.Dispose();
        _stockHistory.Dispose();
    }

    private static SpoolData Foil(string name, string category, int amount = 3) => Foil(name, category, amount, 5);

    private static SpoolData Foil(string name, string category, SpoolAmount amount, SpoolAmount needAmount)
        => SpoolData.New(name, category, amount, needAmount);

    private void AddFoils(params SpoolData[] foils) => _manager.Spools.AddOrUpdate(foils);

    private static IElement Tab(IRenderedComponent<FoilsViewer> page, string category)
        => Assert.Single(page.FindAll("[role=tab]"), tab => string.Equals(tab.TextContent.Trim(), category, StringComparison.Ordinal));

    private static string[] Cards(IRenderedComponent<FoilsViewer> page)
        => [.. page.FindComponents<FlareCard>().Select(card => card.Find("*").TextContent)];

    private static void AssertButtons(IRenderedComponent<FoilsViewer> page, bool canAdd, bool canRemove)
    {
        Assert.Equal(canAdd, !page.Find(AddButton).HasAttribute("disabled"));
        Assert.Equal(canRemove, !page.Find(RemoveButton).HasAttribute("disabled"));
    }
}