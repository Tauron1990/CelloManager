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
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using OrdersPage = CelloManager.UI.Pages.Orders;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>Uses the page like a user: every control is found by its visible or accessible name.</summary>
public sealed class CustomOrderTests : OrderTestContext
{
    private const string Dialog = "[role=dialog]";
    private const string Open = "Eigene Bestellung";
    private const string Place = "Bestellen";
    private const string Cancel = "Abbrechen";
    private const string Add = "Hinzufügen";
    private const string Adopt = "Bedarf übernehmen";
    private const string NewFoil = "Neue Folie eingeben";
    private const string Clear = "Eingabe leeren";
    private const string KnownFoil = "Vorhandene Folie wählen";
    private const string OpenMail = "E-Mail danach öffnen";
    private const string AmountMissing = "Bitte die Menge eingeben.";
    private const string AmountInvalid = "Der Wert muss zwischen 1 und 32766 liegen.";
    private const string PendingInput = "Die angefangene Eingabe ist noch nicht in der Liste.";
    private const string TooMany = "Es wurde nichts geändert.";
    private const string Link = "mailto:a@example.com?subject=Folien&body=Text";

    private static readonly SpoolData Matt50 = SpoolData.New("50", "Matt", 0, 3);
    private static readonly SpoolData Matt70 = SpoolData.New("70", "Matt", 0, 4);
    private static readonly SpoolData Gloss60 = SpoolData.New("60", "Glanz", 0, 1);

    public CustomOrderTests() => Spools.Spools.AddOrUpdate([Matt50, Matt70, Gloss60]);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ButtonOpensAnEmptyDialogWithAndWithoutOrders(bool hasOrder)
    {
        if(hasOrder)
        {
            Orders.Pending.AddOrUpdate(PendingOrder.New([Matt50], spool => spool.NeedAmount));
        }

        IRenderedComponent<OrdersPage> page = await OpenDialog();

        Assert.Empty(PositionLabels(page));
        Assert.Equal((null, null), (Value(Field(page, "Menge")), SelectedFoil(page)));
        Assert.Contains("Gesamt: 0 Rollen", DialogText(page), StringComparison.Ordinal);
        Assert.DoesNotContain(PendingInput, DialogText(page), StringComparison.Ordinal);
        AssertDisabled(page, Place, true);
        AssertDisabled(page, Add, true);
    }

    [Fact]
    public void EmptyPageMentionsBothWaysToOrder()
    {
        string text = Render<OrdersPage>().FindComponent<FlareEmptyState>().Markup;

        Assert.Contains("„Bestellen“", text, StringComparison.Ordinal);
        Assert.Contains("„Eigene Bestellung“", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task KnownFoilsAreOfferedSortedPerCategoryAndCanBeSearched()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();

        Assert.Equal(["Glanz 60", "Matt 70", "Matt 50"], await Choices(page));

        await FoilBox(page).InputAsync("glanz");
        page.WaitForAssertion(() => Assert.Equal(["Glanz 60"], Options(page)));
    }

    /// <summary>The select keeps its search text, so that the text for the next foil would be appended to it.</summary>
    [Theory]
    [InlineData(Add)]
    [InlineData(Clear)]
    public async Task SearchTextIsDiscardedWithTheInput(string button)
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await Choices(page);
        await FoilBox(page).InputAsync("glanz");
        page.WaitForAssertion(() => Assert.Equal(["Glanz 60"], Options(page)));
        await page.Find("[role=option]").ClickAsync();
        await Input(page, "Menge", "1");

        await Click(page, button);

        Assert.Equal(["Glanz 60", "Matt 70", "Matt 50"], await Choices(page));
    }

    [Fact]
    public async Task KnownAndNewFoilsAreOrderedAsEntered()
    {
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        IRenderedComponent<OrdersPage> page = await OpenDialog();

        await AddKnown(page, "Matt 50", "3");
        await AddNew(page, "100", "Glanz", "2");

        page.WaitForAssertion(() => Assert.Equal(["Matt 50", "Glanz 100 (neu)"], PositionLabels(page)));
        Assert.Equal(["3", "2"], [Value(Field(page, "Matt 50")), Value(Field(page, "Glanz 100 (neu)"))]);
        Assert.Contains("Gesamt: 5 Rollen", DialogText(page), StringComparison.Ordinal);

        await Click(page, Place);

        AssertPlaced(("50", "Matt", 3), ("100", "Glanz", 2));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        page.WaitForAssertion(() => Assert.Single(page.FindComponents<FlareCard>()));
        notifications.WaitForAssertion(() => Assert.Contains("Die Bestellung wurde angelegt.", notifications.Markup, StringComparison.Ordinal));
        Assert.Equal(0, Orders.PlacedOrders);
        Assert.Empty(OpenedLinks());
    }

    [Fact]
    public async Task NewFoilFollowsTheRulesOfTheEditor()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await Click(page, NewFoil);
        await Input(page, "Menge", "1");
        await Input(page, "Name", "Matt");
        await Input(page, "Kategorie", "--");
        page.WaitForAssertion(() =>
                              {
                                  Assert.Contains("Der Name muss mit einer Zahl beginnen.", DialogText(page), StringComparison.Ordinal);
                                  Assert.Contains("Die Kategorie muss Buchstaben oder Ziffern enthalten.", DialogText(page), StringComparison.Ordinal);
                              });
        AssertDisabled(page, Add, true);

        // The characters that the editor removes silently.
        await Input(page, "Name", "50/");
        await Input(page, "Kategorie", "M att");
        await Click(page, Add);

        page.WaitForAssertion(() => Assert.Equal(["Matt 50"], PositionLabels(page)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("32767")]
    public async Task InvalidAmountCannotBeAdded(string amount)
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await Choose(page, "Matt 50");
        await Input(page, "Menge", amount);

        AssertDisabled(page, Add, true);
        Assert.Equal(amount.Length > 0, DialogText(page).Contains(AmountInvalid, StringComparison.Ordinal));

        await Input(page, "Menge", "32766");
        AssertDisabled(page, Add, false);
    }

    [Fact]
    public async Task AddingAFoilAgainAddsTheAmounts()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        await AddNew(page, "50", "Matt", "4");
        await AddNew(page, "50", "matt", "1");

        page.WaitForAssertion(() => Assert.Equal(["Matt 50", "matt 50 (neu)"], PositionLabels(page)));
        Assert.Equal("7", Value(Field(page, "Matt 50")));

        await Click(page, Place);
        AssertPlaced(("50", "Matt", 7), ("50", "matt", 1));
    }

    [Fact]
    public async Task SumAboveTheLimitChangesNothing()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "32760");
        await AddKnown(page, "Matt 50", "6");
        page.WaitForAssertion(() => Assert.Equal("32766", Value(Field(page, "Matt 50"))));

        await AddKnown(page, "Matt 50", "1");

        page.WaitForAssertion(() => Assert.Contains(TooMany, DialogText(page), StringComparison.Ordinal));
        Assert.Equal("32766", Value(Field(page, "Matt 50")));
        Assert.Equal("1", Value(Field(page, "Menge")));

        // The next successful change removes the message.
        await Input(page, "Matt 50", "5");
        await Click(page, Add);
        page.WaitForAssertion(() => Assert.Equal("6", Value(Field(page, "Matt 50"))));
        Assert.DoesNotContain(TooMany, DialogText(page), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", AmountMissing)]
    [InlineData("0", AmountInvalid)]
    [InlineData("32767", AmountInvalid)]
    public async Task InvalidAmountInTheListBlocksTheOrder(string input, string expected)
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        await AddKnown(page, "Glanz 60", "1");

        await Input(page, "Matt 50", input);
        page.WaitForAssertion(() => Assert.Contains(expected, DialogText(page), StringComparison.Ordinal));
        AssertDisabled(page, Place, true);

        await Input(page, "Matt 50", "8");
        AssertDisabled(page, Place, false);
        page.WaitForAssertion(() => Assert.Contains("Gesamt: 9 Rollen", DialogText(page), StringComparison.Ordinal));
        await Click(page, Place);
        AssertPlaced(("50", "Matt", 8), ("60", "Glanz", 1));
    }

    [Fact]
    public async Task RemovedPositionIsNotOrderedAndNoLongerBlocks()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        await AddKnown(page, "Glanz 60", "1");
        await Input(page, "Matt 50", "0");
        AssertDisabled(page, Place, true);

        await RemoveButton(page, "Matt 50").ClickAsync();

        page.WaitForAssertion(() => Assert.Contains("Gesamt: 1 Rolle", DialogText(page), StringComparison.Ordinal));
        Assert.DoesNotContain("Gesamt: 1 Rollen", DialogText(page), StringComparison.Ordinal);
        await Click(page, Place);
        AssertPlaced(("60", "Glanz", 1));
    }

    [Fact]
    public async Task RemovingTheLastPositionBlocksTheOrder()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        AssertDisabled(page, Place, false);

        await RemoveButton(page, "Matt 50").ClickAsync();

        AssertDisabled(page, Place, true);
    }

    [Theory]
    [InlineData("foil")]
    [InlineData("amount")]
    [InlineData("name")]
    [InlineData("category")]
    public async Task StartedInputBlocksTheOrderAndIsPointedOut(string started)
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        AssertDisabled(page, Place, false);

        switch (started)
        {
            case "foil":
                await Choose(page, "Glanz 60");
                break;
            case "amount":
                await Input(page, "Menge", "1");
                break;
            default:
                await Click(page, NewFoil);
                AssertDisabled(page, Place, false);
                await Input(page, started == "name" ? "Name" : "Kategorie", "5");
                break;
        }

        page.WaitForAssertion(() => Assert.Contains(PendingInput, DialogText(page), StringComparison.Ordinal));
        AssertDisabled(page, Place, true);

        await Click(page, Clear);

        AssertDisabled(page, Place, false);
        Assert.DoesNotContain(PendingInput, DialogText(page), StringComparison.Ordinal);
        Assert.Equal(["Matt 50"], PositionLabels(page));
    }

    [Fact]
    public async Task ChangingTheKindOfInputDiscardsTheHiddenFields()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        await Choose(page, "Glanz 60");
        AssertDisabled(page, Place, true);

        await Click(page, NewFoil);
        AssertDisabled(page, Place, false);

        await Input(page, "Name", "5");
        AssertDisabled(page, Place, true);
        await Click(page, KnownFoil);
        AssertDisabled(page, Place, false);
        Assert.Null(SelectedFoil(page));
    }

    [Fact]
    public async Task MarkForNewFoilsFollowsOtherClients()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        await AddNew(page, "100", "Glanz", "2");
        page.WaitForAssertion(() => Assert.Equal(["Matt 50", "Glanz 100 (neu)"], PositionLabels(page)));

        Spools.Spools.Edit(update =>
                           {
                               update.RemoveKey(Matt50.Id);
                               update.AddOrUpdate(SpoolData.New("55", "Matt", 0, 3));
                               update.AddOrUpdate(SpoolData.New("100", "Glanz", 0, 0));
                           });

        page.WaitForAssertion(() => Assert.Equal(["Matt 50 (neu)", "Glanz 100"], PositionLabels(page)));
        await Click(page, Place);
        AssertPlaced(("50", "Matt", 3), ("100", "Glanz", 2));
    }

    [Fact]
    public async Task SelectedFoilThatDisappearsCanStillBeAddedAsNew()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await Choose(page, "Matt 50");
        await Input(page, "Menge", "3");

        Spools.Spools.RemoveKey(Matt50.Id);
        await Click(page, Add);

        page.WaitForAssertion(() => Assert.Equal(["Matt 50 (neu)"], PositionLabels(page)));
    }

    [Fact]
    public async Task BrowserSelectsTheAmountOfAPositionOnFocus()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        await AddKnown(page, "Matt 70", "4");

        await SelectOnFocusAssert.BrowserSelects(JSInterop, PositionLabels(page).Select(label => Field(page, label)), 2);
    }

    [Fact]
    public async Task AdoptingTheNeedKeepsTheEnteredAmounts()
    {
        Orders.CanPlaceOrder.OnNext(true);
        Orders.Missing = [new("50", "Matt", 9), new("60", "Glanz", 1), new("70", "Matt", 4)];
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");

        await Click(page, Adopt);

        page.WaitForAssertion(() => Assert.Equal(["Matt 50", "Glanz 60", "Matt 70"], PositionLabels(page)));
        await Click(page, Place);
        AssertPlaced(("50", "Matt", 3), ("60", "Glanz", 1), ("70", "Matt", 4));
    }

    [Fact]
    public async Task AdoptingTheNeedIsPossibleOnlyIfSomethingIsMissing()
    {
        Orders.CanPlaceOrder.OnNext(false);
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        AssertDisabled(page, Adopt, true);

        Orders.CanPlaceOrder.OnNext(true);
        AssertDisabled(page, Adopt, false);

        Orders.CanPlaceOrder.OnNext(false);
        AssertDisabled(page, Adopt, true);
    }

    [Fact]
    public async Task NeedThatWasOrderedElsewhereIsReported()
    {
        Orders.CanPlaceOrder.OnNext(true);
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        IRenderedComponent<OrdersPage> page = await OpenDialog();

        await Click(page, Adopt);

        notifications.WaitForAssertion(() => Assert.Contains("Es gibt nichts zu bestellen.", notifications.Markup, StringComparison.Ordinal));
        Assert.Empty(PositionLabels(page));
    }

    [Fact]
    public async Task FailedAdoptionIsReportedAndCanBeRepeated()
    {
        Orders.CanPlaceOrder.OnNext(true);
        Orders.Missing = [new("60", "Glanz", 1)];
        Orders.RequestError = new HttpRequestException("Server nicht erreichbar");
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        AssertDisabled(page, Adopt, false);

        ErrorMessage error = await ReportedError(() => Button(page, Adopt).ClickAsync());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Orders.RequestError = null;
        await Click(page, Adopt);
        page.WaitForAssertion(() => Assert.Equal(["Glanz 60"], PositionLabels(page)));
    }

    /// <summary>Otherwise the order would be placed without the positions that arrive a moment later.</summary>
    [Fact]
    public async Task OrderWaitsForTheAdoptedNeed()
    {
        Orders.CanPlaceOrder.OnNext(true);
        Orders.Missing = [new("60", "Glanz", 1)];
        Orders.MissingGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        AssertDisabled(page, Place, false);

        Task adopting = Button(page, Adopt).ClickAsync();
        AssertDisabled(page, Place, true);
        Orders.MissingGate.SetResult();
        await Finish(adopting);

        AssertDisabled(page, Place, false);
        Assert.Equal(["Matt 50", "Glanz 60"], PositionLabels(page));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SwitchStartsWithTheOptionAndDecidesAboutTheMail(bool option)
    {
        Mails.Current.OnNext(OrderMailSettings.Default with { OpenOnOrder = option });
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        Assert.Equal(option, MailSwitch(page).HasAttribute("checked"));

        await Click(page, Place);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        page.WaitForAssertion(() => Assert.Equal(option ? [Link] : [], OpenedLinks()));

        await OpenDialog(page);
        await AddKnown(page, "Matt 50", "3");
        await MailSwitch(page).ChangeAsync(!option);
        await Click(page, Place);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));

        page.WaitForAssertion(() => Assert.Single(OpenedLinks()));
        EntityId[] placed = [.. Orders.Pending.Items.OrderBy(order => order.Time).Select(order => order.Id)];
        Assert.Equal([placed[option ? 0 : 1]], Mails.Requested);

        // The changed switch applies to one order only.
        await OpenDialog(page);
        Assert.Equal(option, MailSwitch(page).HasAttribute("checked"));
        Assert.Empty(Mails.Saved);
    }

    [Fact]
    public async Task FailedMailKeepsTheOrder()
    {
        Mails.Current.OnNext(OrderMailSettings.Default with { OpenOnOrder = true });
        Mails.Result = new ErrorMessage("Bestell-E-Mail", "Vorlage fehlerhaft");
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        AssertDisabled(page, Place, false);

        ErrorMessage error = await ReportedError(() => Button(page, Place).ClickAsync());

        Assert.Equal("Vorlage fehlerhaft", error.Message);
        AssertPlaced(("50", "Matt", 3));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        notifications.WaitForAssertion(() => Assert.Contains("Die Bestellung wurde angelegt.", notifications.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task FailedOrderKeepsTheInputAndCanBeRepeated()
    {
        Mails.Current.OnNext(OrderMailSettings.Default with { OpenOnOrder = true });
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        AssertDisabled(page, Place, false);
        Orders.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Button(page, Place).ClickAsync());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.Equal("3", Value(Field(page, "Matt 50")));
        Assert.Empty(Mails.Requested);
        Orders.RequestError = null;
        await Click(page, Place);
        AssertPlaced(("50", "Matt", 3));
    }

    [Fact]
    public async Task CancelOrdersNothingAndDiscardsTheInput()
    {
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        await Input(page, "Menge", "2");

        await Click(page, Cancel);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        Assert.Empty(Orders.CustomOrders);

        await OpenDialog(page);
        Assert.Empty(PositionLabels(page));
        Assert.Null(Value(Field(page, "Menge")));
    }

    [Fact]
    public async Task LateAnswerDoesNotCloseTheReopenedDialog()
    {
        Orders.CustomOrderGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        await AddKnown(page, "Matt 50", "3");
        AssertDisabled(page, Place, false);
        Task placing = Button(page, Place).ClickAsync();
        AssertDisabled(page, Place, true);
        await Click(page, Cancel);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        await OpenDialog(page);
        await AddKnown(page, "Glanz 60", "1");

        Orders.CustomOrderGate.SetResult();
        await Finish(placing);

        page.WaitForAssertion(() => Assert.Single(page.FindComponents<FlareCard>()));
        AssertPlaced(("50", "Matt", 3));
        Assert.Equal(["Glanz 60"], PositionLabels(page));
        AssertDisabled(page, Place, false);
    }

    [Fact]
    public async Task LateNeedDoesNotAppearInTheReopenedDialog()
    {
        Orders.CanPlaceOrder.OnNext(true);
        Orders.Missing = [new("60", "Glanz", 1)];
        Orders.MissingGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IRenderedComponent<OrdersPage> page = await OpenDialog();
        AssertDisabled(page, Adopt, false);
        Task adopting = Button(page, Adopt).ClickAsync();
        await Click(page, Cancel);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        await OpenDialog(page);
        await AddKnown(page, "Matt 50", "3");

        Orders.MissingGate.SetResult();
        await Finish(adopting);

        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Equal(["Matt 50"], PositionLabels(page));
    }

    private void AssertPlaced(params (string Name, string Category, int Amount)[] expected)
        => Assert.Equal(
            expected,
            Assert.Single(Orders.CustomOrders).Select(position => (position.Name.Value, position.Category.Value, position.Amount.Value)));

    private string[] OpenedLinks()
        => [.. Services.GetRequiredService<BunitNavigationManager>().History.Select(entry => entry.Uri).Where(uri => uri.StartsWith("mailto:", StringComparison.Ordinal))];

    private async Task<IRenderedComponent<OrdersPage>> OpenDialog()
    {
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();
        await OpenDialog(page);
        return page;
    }

    private static async Task OpenDialog(IRenderedComponent<OrdersPage> page)
    {
        await Button(page, Open).ClickAsync();
        page.WaitForAssertion(() => Assert.Contains(Open, page.Find(Dialog).TextContent, StringComparison.Ordinal));
    }

    private static async Task AddKnown(IRenderedComponent<OrdersPage> page, string foil, string amount)
    {
        if(page.Find(Dialog).QuerySelector("[role=combobox]") is null)
        {
            await Click(page, KnownFoil);
        }

        await Choose(page, foil);
        await Input(page, "Menge", amount);
        await Click(page, Add);
    }

    private static async Task AddNew(IRenderedComponent<OrdersPage> page, string name, string category, string amount)
    {
        if(page.Find(Dialog).QuerySelector("[role=combobox]") is not null)
        {
            await Click(page, NewFoil);
        }

        await Input(page, "Name", name);
        await Input(page, "Kategorie", category);
        await Input(page, "Menge", amount);
        await Click(page, Add);
    }

    private static async Task Click(IRenderedComponent<OrdersPage> page, string button)
    {
        AssertDisabled(page, button, false);
        await Button(page, button).ClickAsync();
    }

    private static Task Input(IRenderedComponent<OrdersPage> page, string label, string value) => Field(page, label).InputAsync(value);

    private static async Task Choose(IRenderedComponent<OrdersPage> page, string foil)
    {
        await Choices(page);
        await page.FindAll("[role=option]").Single(option => HasText(option, foil)).ClickAsync();
        page.WaitForAssertion(() => Assert.Equal(foil, SelectedFoil(page)));
    }

    private static async Task<string[]> Choices(IRenderedComponent<OrdersPage> page)
    {
        await FoilBox(page).ClickAsync();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("[role=option]")));
        return Options(page);
    }

    private static string[] Options(IRenderedComponent<OrdersPage> page) => [.. page.FindAll("[role=option]").Select(option => option.TextContent.Trim())];

    private static Task Finish(Task request) => request.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

    private static void AssertDisabled(IRenderedComponent<OrdersPage> page, string button, bool expected)
        => page.WaitForAssertion(() => Assert.Equal(expected, Button(page, button).HasAttribute("disabled")));

    private static string DialogText(IRenderedComponent<OrdersPage> page) => page.Find(Dialog).TextContent;

    private static IElement RemoveButton(IRenderedComponent<OrdersPage> page, string foil) => page.Find($"{Dialog} button[aria-label='{foil} entfernen']");

    /// <summary>The labels of the amounts in the list; each one has a button to remove it.</summary>
    private static string[] PositionLabels(IRenderedComponent<OrdersPage> page)
    {
        string[] labels = [.. page.Find(Dialog).QuerySelectorAll("label[for]").Select(LabelText).Except(["Folie", "Menge", "Name", "Kategorie", OpenMail])];
        Assert.Equal(
            labels.Select(label => $"{label.Replace(" (neu)", string.Empty, StringComparison.Ordinal)} entfernen"),
            page.FindAll($"{Dialog} button[aria-label$=' entfernen']").Select(button => button.GetAttribute("aria-label")));
        return labels;
    }

    private static IElement FoilBox(IRenderedComponent<OrdersPage> page)
        => Assert.Single(
            page.FindAll($"{Dialog} [role=combobox]"),
            box => page.Find($"[id='{box.GetAttribute("aria-labelledby")}']").TextContent.Trim().TrimEnd('*').Trim() == "Folie");

    /// <summary>The select shows its value next to the search field; the placeholder has an element of its own.</summary>
    private static string? SelectedFoil(IRenderedComponent<OrdersPage> page)
    {
        IElement value = FoilBox(page).ParentElement!.QuerySelector(".flare-select__value")!;
        return value.ChildElementCount == 0 ? value.TextContent.Trim() : null;
    }

    private static IElement MailSwitch(IRenderedComponent<OrdersPage> page)
        => Assert.Single(page.Find(Dialog).QuerySelectorAll("label"), label => LabelText(label) == OpenMail).QuerySelector("input")!;

    private static IElement Field(IRenderedComponent<OrdersPage> page, string label)
    {
        IElement element = Assert.Single(page.Find(Dialog).QuerySelectorAll("label[for]"), candidate => LabelText(candidate) == label);
        return page.Find($"[id='{element.GetAttribute("for")}']");
    }

    private static string LabelText(IElement label) => label.TextContent.Trim().TrimEnd('*').Trim();

    private static string? Value(IElement control) => control.GetAttribute("value") is { Length: > 0 } value ? value : null;
}
