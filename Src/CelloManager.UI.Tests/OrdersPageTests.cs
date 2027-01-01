// ReSharper disable All
using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Flare.Components;
using Xunit;
using OrdersPage = CelloManager.UI.Pages.Orders;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

public sealed class OrdersPageTests : OrderTestContext
{
    private const string Dialog = "[role=dialog]";
    private const string Complete = "Abschließen";
    private const string Book = "Lieferung buchen";
    private const string BookDeviations = "Mit Abweichungen buchen";
    private const string NoOrders = "Keine offenen Bestellungen";
    private const string AmountMissing = "Bitte die gelieferte Menge eingeben.";
    private const string AmountInvalid = "Der Wert muss zwischen 0 und 32766 liegen.";

    private static readonly DateTimeOffset Time = new(2026, 12, 29, 13, 30, 0, TimeSpan.Zero);
    private static readonly SpoolData Matt50 = SpoolData.New("50", "Matt", 0, 3);
    private static readonly SpoolData Matt70 = SpoolData.New("70", "Matt", 0, 4);
    private static readonly SpoolData Gloss60 = SpoolData.New("60", "Glanz", 0, 1);

    [Fact]
    public void ShowsHintWithoutOrders()
    {
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();

        Assert.Contains(NoOrders, page.Markup, StringComparison.Ordinal);
        Assert.Empty(page.FindComponents<FlareCard>());
    }

    [Fact]
    public void ShowsOneCardPerOrderWithTheNewestFirst()
    {
        AddOrder(Time.AddDays(-1), Matt50);
        AddOrder(Time, Gloss60);
        AddOrder(Time.AddDays(-2), Matt70);

        string[] cards = Cards(Render<OrdersPage>());

        Assert.Equal(3, cards.Length);
        Assert.Contains(Title(Time), cards[0], StringComparison.Ordinal);
        Assert.Contains(Title(Time.AddDays(-1)), cards[1], StringComparison.Ordinal);
        Assert.Contains(Title(Time.AddDays(-2)), cards[2], StringComparison.Ordinal);
    }

    [Fact]
    public void CardListsTheSpoolsPerCategoryAndTheTotal()
    {
        AddOrder(Time, Matt50, Matt70, Gloss60);

        string card = Assert.Single(Cards(Render<OrdersPage>()));

        Assert.Matches(@"8 Rollen.*Glanz\s*▾\s*60: 1\s*Matt\s*▾\s*70: 4\s*50: 3\s*Abschließen", card.ReplaceLineEndings(" "));
    }

    [Fact]
    public async Task BrowserSelectsTheDeliveredAmountOnFocus()
    {
        AddOrder(Time, Matt50, Matt70);

        IRenderedComponent<OrdersPage> page = await OpenDialog();

        await SelectOnFocusAssert.BrowserSelects(JSInterop, page.FindAll($"{Dialog} input[type=number]"), 2);
    }

    [Fact]
    public void CardUsesTheSingularForOneSpool()
    {
        AddOrder(Time, Gloss60);

        Assert.Matches("1 Rolle(?!n)", Assert.Single(Cards(Render<OrdersPage>())));
    }

    [Fact]
    public void ChangesFromOtherClientsAreShown()
    {
        PendingOrder first = AddOrder(Time, Matt50);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();
        Assert.Single(Cards(page));

        AddOrder(Time.AddDays(1), Gloss60);
        page.WaitForAssertion(() => Assert.Equal(2, Cards(page).Length));

        Orders.Pending.RemoveKey(first.Id);
        page.WaitForAssertion(() => Assert.Contains("60: 1", Assert.Single(Cards(page)), StringComparison.Ordinal));
    }

    [Fact]
    public async Task DialogStartsWithTheOrderedAmountsAndBooksNothingYet()
    {
        AddOrder(Time, Matt50, Gloss60);

        IRenderedComponent<OrdersPage> page = await OpenDialog();

        Assert.Equal("3", Field(page, "Matt 50").GetAttribute("value"));
        Assert.Equal("1", Field(page, "Glanz 60").GetAttribute("value"));
        Assert.DoesNotMatch("Abweichung:|Abweichende Positionen", page.Find(Dialog).TextContent);
        Assert.Empty(Orders.Completed);
    }

    [Fact]
    public async Task MatchingDeliveryIsBookedAndRemovesTheCard()
    {
        PendingOrder order = AddOrder(Time, Matt50, Gloss60);
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        IRenderedComponent<OrdersPage> page = await OpenDialog();

        await Button(page, Book).ClickAsync();

        AssertBooked(order, (Matt50, 3), (Gloss60, 1));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        page.WaitForAssertion(() => Assert.Contains(NoOrders, page.Markup, StringComparison.Ordinal));
        notifications.WaitForAssertion(() => Assert.Contains("Die Lieferung wurde gebucht.", notifications.Markup, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("1", 1, "Abweichung: -2")]
    [InlineData("0", 0, "Abweichung: -3")]
    [InlineData("5", 5, "Abweichung: +2")]
    public async Task DeviationIsPointedOutAndTheDeliveredAmountIsBooked(string input, int delivered, string expected)
    {
        PendingOrder order = AddOrder(Time, Matt50, Gloss60);
        IRenderedComponent<OrdersPage> page = await OpenDialog();

        await Field(page, "Matt 50").InputAsync(input);

        page.WaitForAssertion(() =>
                              {
                                  string dialog = page.Find(Dialog).TextContent;
                                  Assert.Contains(expected, dialog, StringComparison.Ordinal);
                                  Assert.Contains("Abweichende Positionen: 1 von 2", dialog, StringComparison.Ordinal);
                              });
        await Button(page, BookDeviations).ClickAsync();

        AssertBooked(order, (Matt50, delivered), (Gloss60, 1));
    }

    [Fact]
    public async Task CorrectingADeviationRemovesTheWarning()
    {
        AddOrder(Time, Matt50);
        IRenderedComponent<OrdersPage> page = await OpenDialog();

        await Field(page, "Matt 50").InputAsync("1");
        page.WaitForAssertion(() => Button(page, BookDeviations));
        await Field(page, "Matt 50").InputAsync("3");

        page.WaitForAssertion(() =>
                              {
                                  Assert.False(Button(page, Book).HasAttribute("disabled"));
                                  Assert.DoesNotMatch("Abweichung:|Abweichende Positionen", page.Find(Dialog).TextContent);
                              });
    }

    [Theory]
    [InlineData("", AmountMissing)]
    [InlineData("-1", AmountInvalid)]
    [InlineData("32767", AmountInvalid)]
    public async Task InvalidAmountCannotBeBooked(string input, string expected)
    {
        AddOrder(Time, Matt50, Gloss60);
        IRenderedComponent<OrdersPage> page = await OpenDialog();

        await Field(page, "Matt 50").InputAsync(input);

        page.WaitForAssertion(() =>
                              {
                                  Assert.Contains(expected, page.Find(Dialog).TextContent, StringComparison.Ordinal);
                                  Assert.True(BookButton(page).HasAttribute("disabled"));
                              });

        await Field(page, "Matt 50").InputAsync("3");
        page.WaitForAssertion(() => Assert.False(Button(page, Book).HasAttribute("disabled")));
    }

    [Fact]
    public async Task CancelBooksNothingAndDiscardsTheInput()
    {
        AddOrder(Time, Matt50);
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await Field(page, "Matt 50").InputAsync("1");

        await Button(page, "Abbrechen").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        Assert.Empty(Orders.Completed);
        Assert.Single(Cards(page));

        await OpenDialog(page);
        Assert.Equal("3", Field(page, "Matt 50").GetAttribute("value"));
    }

    [Fact]
    public async Task OrderCompletedElsewhereIsReportedInTheDialog()
    {
        PendingOrder order = AddOrder(Time, Matt50);
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        Orders.Pending.RemoveKey(order.Id);
        page.WaitForAssertion(() => Assert.Empty(Cards(page)));

        await Button(page, Book).ClickAsync();

        page.WaitForAssertion(() => Assert.Contains("Die Bestellung ist nicht mehr offen.", page.Find(Dialog).TextContent, StringComparison.Ordinal));
        Assert.Empty(Orders.Completed);
    }

    [Fact]
    public async Task OrderChangedElsewhereIsReportedInTheDialogAndCanBeOpenedAgain()
    {
        PendingOrder order = AddOrder(Time, Matt50);
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        PendingOrder changed = PendingOrder.New([Gloss60], _ => 3) with { Id = order.Id, Time = Time };
        Orders.Pending.AddOrUpdate(changed);
        page.WaitForAssertion(() => Assert.Contains("60: 3", Assert.Single(Cards(page)), StringComparison.Ordinal));

        await Button(page, Book).ClickAsync();

        page.WaitForAssertion(() => Assert.Contains("Die Bestellung wurde inzwischen geändert.", page.Find(Dialog).TextContent, StringComparison.Ordinal));
        Assert.Empty(Orders.Completed);
        await Button(page, "Abbrechen").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        await OpenDialog(page);
        await Button(page, Book).ClickAsync();
        AssertBooked(changed, (Gloss60, 3));
    }

    [Fact]
    public async Task FailedBookingKeepsTheInputAndCanBeRepeated()
    {
        PendingOrder order = AddOrder(Time, Matt50);
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await Field(page, "Matt 50").InputAsync("2");
        page.WaitForAssertion(() => Button(page, BookDeviations));
        Orders.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Button(page, BookDeviations).ClickAsync());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.Equal("2", Field(page, "Matt 50").GetAttribute("value"));
        Orders.RequestError = null;
        page.WaitForAssertion(() => Assert.False(Button(page, BookDeviations).HasAttribute("disabled")));
        await Button(page, BookDeviations).ClickAsync();
        AssertBooked(order, (Matt50, 2));
    }

    [Fact]
    public async Task LateAnswerDoesNotCloseTheDialogOfAnotherOrder()
    {
        AddOrder(Time, Matt50);
        AddOrder(Time.AddDays(-1), Gloss60);
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        Orders.CompletionGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task booking = Button(page, Book).ClickAsync();
        await Button(page, "Abbrechen").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        await OpenDialog(page, 1);

        Orders.CompletionGate.SetResult();
        await booking.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        page.WaitForAssertion(() => Assert.Single(Orders.Completed));

        page.WaitForAssertion(() => Assert.Single(Cards(page)));
        Assert.Equal("1", Field(page, "Glanz 60").GetAttribute("value"));
    }

    private PendingOrder AddOrder(DateTimeOffset time, params SpoolData[] spools)
    {
        PendingOrder order = PendingOrder.New(spools, spool => spool.NeedAmount) with { Time = time };
        Orders.Pending.AddOrUpdate(order);
        return order;
    }

    private void AssertBooked(PendingOrder order, params (SpoolData Spool, int Amount)[] expected)
    {
        CompledOrderRequest request = Assert.Single(Orders.Completed);
        Assert.Equal(order.Id, request.Order.Id);
        Assert.False(request.SkipApplying);
        Assert.NotNull(request.Delivered);
        Assert.Equal(
            expected.Select(item => (item.Spool.Id.Value, item.Amount)).Order(),
            request.Delivered.Select(item => (item.SpoolId.Value, item.Amount.Value)).Order());
    }

    private async Task<IRenderedComponent<OrdersPage>> OpenDialog()
    {
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();
        await OpenDialog(page);
        return page;
    }

    private static async Task OpenDialog(IRenderedComponent<OrdersPage> page, int card = 0)
    {
        await page.FindAll("button").Where(button => HasText(button, Complete)).ElementAt(card).ClickAsync();
        page.WaitForAssertion(() => Assert.Contains("Lieferschein prüfen", page.Find(Dialog).TextContent, StringComparison.Ordinal));
    }

    private static string Title(DateTimeOffset time) => $"Bestellung vom {time.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)}";

    private static string[] Cards(IRenderedComponent<OrdersPage> page)
        => [.. page.FindComponents<FlareCard>().Select(card => card.Find("*").TextContent)];

    private static IElement BookButton(IRenderedComponent<OrdersPage> page)
        => Assert.Single(page.FindAll("button"), button => HasText(button, Book) || HasText(button, BookDeviations));

    private static IElement Field(IRenderedComponent<OrdersPage> page, string label)
    {
        IElement element = Assert.Single(
            page.Find(Dialog).QuerySelectorAll("label[for]"),
            candidate => string.Equals(candidate.TextContent.Trim().TrimEnd('*').Trim(), label, StringComparison.Ordinal));
        return page.Find($"[id='{element.GetAttribute("for")}']");
    }
}
