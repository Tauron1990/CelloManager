// ReSharper disable All
using System.Reactive.Linq;
using Bunit;
using CelloManager.UI.Pages;
using CelloManager.UI.ViewModels.Foil;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class PriceEditorTests : EditorTestContext
{
    private const string Saved = "Der Preis wurde gespeichert.";

    public PriceEditorTests()
    {
        AddFoils(Foil("50", "Matt"), Foil("60", "Glanz"), Foil("70", "Matt"));
        Prices.Prices["Matt"] = PriceDefinition.New("Matt", 3.5, 10);
    }

    [Fact]
    public async Task OffersEveryCategoryOnceAndFollowsChanges()
    {
        using PriceEditorViewModel editor = CreateEditor();
        await WaitUntil(() => editor.Categories is ["Glanz", "Matt"]);

        AddFoils(Foil("50", "Klar"));

        await WaitUntil(() => editor.Categories is ["Glanz", "Klar", "Matt"]);
    }

    [Fact]
    public async Task SelectingACategoryLoadsItsPrice()
    {
        using PriceEditorViewModel editor = CreateEditor();
        await AssertCanExecute(editor.SaveCommand.CanExecute, false);

        await Select(editor, "Matt");

        await WaitUntil(() => (editor.Price, editor.Lenght) is (3.5, 10d));
        await AssertCanExecute(editor.SaveCommand.CanExecute, true);
    }

    [Fact]
    public async Task MissingPriceShowsEmptyFields()
    {
        using PriceEditorViewModel editor = CreateEditor();
        await Select(editor, "Matt");
        await WaitUntil(() => editor.Price is 3.5);

        await Select(editor, "Glanz");

        await WaitUntil(() => editor.Price is null && editor.Lenght is null);
        await AssertCanExecute(editor.SaveCommand.CanExecute, false);
    }

    [Theory]
    [InlineData(0d, 0.5, true)]
    [InlineData(2147483646d, 32766.5, true)]
    [InlineData(null, 10d, false)]
    [InlineData(-0.01, 10d, false)]
    [InlineData(2147483647d, 10d, false)]
    [InlineData(double.NaN, 10d, false)]
    [InlineData(3.5, null, false)]
    [InlineData(3.5, 0d, false)]
    [InlineData(3.5, -1d, false)]
    [InlineData(3.5, 32767d, false)]
    public async Task InvalidPriceInputDisablesSaving(double? price, double? lenght, bool canSave)
    {
        using PriceEditorViewModel editor = CreateEditor();
        await Select(editor, "Glanz");

        editor.Price = price;
        editor.Lenght = lenght;

        await AssertCanExecute(editor.SaveCommand.CanExecute, canSave);
        Assert.Equal(price is not null && !(price >= 0 && price < int.MaxValue), !string.IsNullOrEmpty(editor.PriceError));
        Assert.Equal(lenght is <= 0 or >= short.MaxValue, !string.IsNullOrEmpty(editor.LenghtError));
    }

    [Fact]
    public async Task LateAnswerOfThePreviousCategoryIsIgnored()
    {
        TaskCompletionSource<Maybe<PriceDefinition>> late = new();
        Prices.PendingFinds["Glanz"] = late;
        using PriceEditorViewModel editor = CreateEditor();

        editor.SelectedCategory = "Glanz";
        await WaitUntil(() => editor.IsLoading);
        await Select(editor, "Matt");
        await WaitUntil(() => editor.Price is 3.5);
        late.SetResult(PriceDefinition.New("Glanz", 99, 99));

        await AssertCanExecute(editor.SaveCommand.CanExecute, true);
        Assert.Equal((3.5, 10d), (editor.Price, editor.Lenght));
    }

    [Fact]
    public async Task SavingIsDisabledWhileLoading()
    {
        TaskCompletionSource<Maybe<PriceDefinition>> pending = new();
        Prices.PendingFinds["Glanz"] = pending;
        using PriceEditorViewModel editor = CreateEditor();
        editor.SelectedCategory = "Glanz";
        await WaitUntil(() => editor.IsLoading);

        editor.Price = 1;
        editor.Lenght = 1;
        await AssertCanExecute(editor.SaveCommand.CanExecute, false);

        pending.SetResult(PriceDefinition.New("Glanz", 7, 8));
        await WaitUntil(() => (editor.IsLoading, editor.Price, editor.Lenght) is (false, 7d, 8d));
        await AssertCanExecute(editor.SaveCommand.CanExecute, true);
    }

    [Fact]
    public async Task FailedLoadIsReportedAndOtherCategoriesStillLoad()
    {
        using PriceEditorViewModel editor = CreateEditor();
        Prices.FindError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Select(editor, "Glanz"));

        Assert.Equal("Server nicht erreichbar", error.Message);
        Prices.FindError = null;
        await Select(editor, "Matt");
        await WaitUntil(() => editor.Price is 3.5);
    }

    [Fact]
    public async Task SavingStoresThePriceOfTheSelectedCategory()
    {
        using PriceEditorViewModel editor = CreateEditor();
        await Select(editor, "Glanz");
        editor.Price = 4.25;
        editor.Lenght = 20;

        await editor.SaveCommand.Execute();

        Assert.Equal(PriceDefinition.New("Glanz", 4.25, 20), Assert.Single(Prices.Updated));
        Assert.Equal(Saved, editor.Message);
        Assert.Equal(("Glanz", 4.25, 20d), (editor.SelectedCategory, editor.Price, editor.Lenght));
    }

    [Fact]
    public async Task ReconnectKeepsTheInput()
    {
        using PriceEditorViewModel editor = CreateEditor();
        await Select(editor, "Matt");
        await WaitUntil(() => editor.Price is 3.5);
        editor.Price = 4;

        Spools.Spools.Edit(update => update.Clear());
        await WaitUntil(() => editor.Categories.Count == 0);
        AddFoils(Foil("50", "Matt"));
        await WaitUntil(() => editor.Categories.Count == 1);

        Assert.Equal(("Matt", 4d), (editor.SelectedCategory, editor.Price));
    }

    [Fact]
    public async Task FailedPriceSaveCanBeRepeated()
    {
        using PriceEditorViewModel editor = CreateEditor();
        await Select(editor, "Matt");
        await WaitUntil(() => editor.Price is 3.5);
        editor.Price = 4;
        Prices.UpdateError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(async () => await editor.SaveCommand.Execute());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.NotEqual(Saved, editor.Message);
        Assert.Equal(4, editor.Price);

        Prices.UpdateError = null;
        await AssertCanExecute(editor.SaveCommand.CanExecute, true);
        await editor.SaveCommand.Execute();
        Assert.Equal(4, Assert.Single(Prices.Updated).Price.Value);
    }

    [Fact]
    public void SavingOneAreaKeepsTheInputOfTheOther()
    {
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        PriceEditorViewModel prices = Services.GetRequiredService<PriceEditorViewModel>();
        Button(page, "Folien", "Neue Folie").Click();
        page.WaitForAssertion(() => Field(page, "Folien", "Name"));
        Field(page, "Folien", "Name").Change("80");

        Tab(page, "Preise").Click();
        page.InvokeAsync(() => prices.SelectedCategory = "Matt");
        page.WaitForAssertion(() =>
                              {
                                  Assert.Equal(3.5, prices.Price);
                                  Assert.False(Field(page, "Preise", "Preis").HasAttribute("disabled"));
                              });
        Field(page, "Preise", "Preis").Change("4");
        Field(page, "Preise", "Länge").Change("20");
        page.WaitForAssertion(() => Assert.False(Button(page, "Preise", "Speichern").HasAttribute("disabled")));
        Button(page, "Preise", "Speichern").Click();

        page.WaitForAssertion(() => Assert.Equal(PriceDefinition.New("Matt", 4, 20), Assert.Single(Prices.Updated)));
        page.WaitForAssertion(() => Assert.Contains(Saved, Panel(page, "Preise").TextContent, StringComparison.Ordinal));
        Tab(page, "Folien").Click();
        Assert.Equal("80", Field(page, "Folien", "Name").GetAttribute("value"));
        Assert.Empty(Spools.Created);
    }

    private PriceEditorViewModel CreateEditor() => new(Dispatcher, Spools, Prices, new InventoryImportSignal());

    private static async Task Select(PriceEditorViewModel editor, string category)
    {
        editor.SelectedCategory = category;
        await WaitUntil(() => !editor.IsLoading);
    }
}