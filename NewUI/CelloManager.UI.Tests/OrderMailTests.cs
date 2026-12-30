// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Flare.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using OrdersPage = CelloManager.UI.Pages.Orders;

namespace CelloManager.UI.Tests;

public sealed class OrderMailTests : OrderTestContext
{
    private const string Dialog = "[role=dialog]";
    private const string Mail = "E-Mail";
    private const string Order = "Bestellen";
    private const string Link = "mailto:a@example.com?subject=Folien&body=Text";
    private static readonly OrderMail LongMail = new("a@example.com", "Folien", "Langer Text\nZeile 2", "mailto:a@example.com?subject=Folien", false);

    [Fact]
    public async Task ButtonOpensTheMailOfItsOrderAsOftenAsWanted()
    {
        AddOrder("50", 0);
        PendingOrder older = AddOrder("60", -1);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();
        IElement[] buttons = [.. page.FindAll("button").Where(button => HasText(button, Mail))];
        Assert.Equal(2, buttons.Length);

        await buttons[1].ClickAsync();
        await page.FindAll("button").Where(button => HasText(button, Mail)).ElementAt(1).ClickAsync();

        page.WaitForAssertion(() => Assert.Equal([Link, Link], OpenedLinks()));
        Assert.Equal([older.Id, older.Id], Mails.Requested);
        Assert.Empty(page.FindAll(Dialog));
        Assert.Empty(Orders.Completed);
    }

    [Fact]
    public async Task LongMailIsShownForCopying()
    {
        Mails.Result = LongMail;
        AddOrder("50", 0);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();

        await Button(page, Mail).ClickAsync();

        page.WaitForAssertion(() => AssertDialog(page));
        Assert.Empty(OpenedLinks());

        await Button(page, "Schließen").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
    }

    [Fact]
    public async Task ReasonForAMissingMailIsReported()
    {
        Mails.Result = new ErrorMessage("Bestell-E-Mail", "Die Bestellung ist nicht mehr offen.");
        AddOrder("50", 0);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();

        ErrorMessage rejected = await ReportedError(() => Button(page, Mail).ClickAsync());
        Mails.RequestError = new HttpRequestException("Server nicht erreichbar");
        ErrorMessage failed = await ReportedError(() => Button(page, Mail).ClickAsync());

        Assert.Equal("Die Bestellung ist nicht mehr offen.", rejected.Message);
        Assert.Equal("Server nicht erreichbar", failed.Message);
        Assert.Empty(OpenedLinks());
        Assert.False(Button(page, Mail).HasAttribute("disabled"));
    }

    [Fact]
    public async Task OrderingOpensNothingByDefault()
    {
        IRenderedComponent<FoilsViewer> page = RenderViewer();

        await Button(page, Order).ClickAsync();

        Assert.Equal(1, Orders.PlacedOrders);
        Assert.Empty(Mails.Requested);
        Assert.Empty(OpenedLinks());
    }

    [Fact]
    public async Task OrderingOpensTheMailOfTheOwnOrderWhenEnabled()
    {
        AddOrder("60", 1);
        IRenderedComponent<FoilsViewer> page = RenderViewer();
        Mails.Current.OnNext(OrderMailSettings.Default with { OpenOnOrder = true });

        await Button(page, Order).ClickAsync();

        page.WaitForAssertion(() => Assert.Equal([Link], OpenedLinks()));
        Assert.Equal([Orders.PlacedOrder.Id], Mails.Requested);
    }

    [Fact]
    public async Task OrderingShowsALongMailInTheFoilViewer()
    {
        Mails.Result = LongMail;
        Mails.Current.OnNext(OrderMailSettings.Default with { OpenOnOrder = true });
        IRenderedComponent<FoilsViewer> page = RenderViewer();

        await Button(page, Order).ClickAsync();

        page.WaitForAssertion(() => AssertDialog(page));
    }

    [Fact]
    public async Task NothingToOrderOpensNoMail()
    {
        Orders.PlaceOrderResult = false;
        Mails.Current.OnNext(OrderMailSettings.Default with { OpenOnOrder = true });
        IRenderedComponent<FoilsViewer> page = RenderViewer();

        await Button(page, Order).ClickAsync();

        Assert.Equal(1, Orders.PlacedOrders);
        Assert.Empty(Mails.Requested);
    }

    [Fact]
    public async Task FailedMailStillReportsThePlacedOrder()
    {
        Mails.Result = new ErrorMessage("Bestell-E-Mail", "Vorlage fehlerhaft");
        Mails.Current.OnNext(OrderMailSettings.Default with { OpenOnOrder = true });
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        IRenderedComponent<FoilsViewer> page = RenderViewer();

        ErrorMessage error = await ReportedError(() => Button(page, Order).ClickAsync());

        Assert.Equal("Vorlage fehlerhaft", error.Message);
        notifications.WaitForAssertion(() => Assert.Contains("Die Bestellung wurde angelegt.", notifications.Markup, StringComparison.Ordinal));
    }

    private static void AssertDialog<TComponent>(IRenderedComponent<TComponent> page)
        where TComponent : IComponent
    {
        IElement dialog = page.Find(Dialog);
        IElement text = Assert.Single(dialog.QuerySelectorAll("textarea"));
        Assert.True(text.HasAttribute("readonly"));
        Assert.Equal(LongMail.Body, (text.GetAttribute("value") ?? text.TextContent).ReplaceLineEndings("\n"));
        Assert.Equal(LongMail.Link, Assert.Single(dialog.QuerySelectorAll("a"), link => HasText(link, "E-Mail ohne Text öffnen")).GetAttribute("href"));
    }

    private IRenderedComponent<FoilsViewer> RenderViewer()
    {
        Spools.Spools.AddOrUpdate(SpoolData.New("50", "Matt", 0, 5));
        Orders.CanPlaceOrder.OnNext(true);
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        page.WaitForAssertion(() => Assert.False(Button(page, Order).HasAttribute("disabled")));
        return page;
    }

    private string[] OpenedLinks()
        => [.. Services.GetRequiredService<BunitNavigationManager>().History.Select(entry => entry.Uri).Where(uri => uri.StartsWith("mailto:", StringComparison.Ordinal))];

    private PendingOrder AddOrder(string name, int days)
    {
        PendingOrder order = PendingOrder.New([SpoolData.New(name, "Matt", 0, 3)], spool => spool.NeedAmount) with { Time = DateTimeOffset.Now.AddDays(days) };
        Orders.Pending.AddOrUpdate(order);
        return order;
    }
}
