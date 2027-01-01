// ReSharper disable All
using System.Reactive.Linq;
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using CelloManager.UI.ViewModels.Foil;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class FoilEditorTests : EditorTestContext
{
    private const string Duplicate = "Eine Folie mit diesem Namen und dieser Kategorie existiert bereits.";
    private const string AlreadyDeleted = "Die Folie wurde inzwischen gelöscht.";
    private const string Dialog = "[role=dialog], [role=alertdialog]";
    private const string Rejected = "Die Änderung wurde nicht übernommen.";

    [Fact]
    public void ShowsFoilAndPriceAreas()
    {
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();

        // The area for import and export contains tabs of its own.
        IElement[] tabs = [.. page.FindAll("[role=tab]").Where(tab => tab.Closest("[role=tabpanel]") is null)];
        Assert.Equal(["Folien", "Preise", "Import / Export", "Verlauf"], tabs.Select(tab => tab.TextContent.Trim()));
        Assert.Equal(["true", "false", "false", "false"], tabs.Select(tab => tab.GetAttribute("aria-selected")));
    }

    [Fact]
    public async Task ListsFoilsByCategoryAndFollowsChanges()
    {
        AddFoils(Foil("50", "Matt"), Foil("60", "Glanz"), Foil("70", "Matt"));
        using FoilEditorViewModel editor = CreateEditor();

        await WaitUntil(() => List(editor) is "Glanz:60|Matt:70,50");

        AddFoils(Foil("40", "Glanz"));
        Spools.Spools.RemoveKey(Foil("70", "Matt").Id);

        await WaitUntil(() => List(editor) is "Glanz:60,40|Matt:50");
    }

    [Fact]
    public void ShowsHintButAllowsCreationWithoutFoils()
    {
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        Assert.Contains("Keine Folien vorhanden", page.Markup, StringComparison.Ordinal);

        Button(page, "Folien", "Neue Folie").Click();
        page.WaitForAssertion(() => Field(page, "Folien", "Name"));
        Field(page, "Folien", "Name").Change("50");
        Field(page, "Folien", "Kategorie").Change("Matt");
        page.WaitForAssertion(() => Assert.False(Button(page, "Folien", "Speichern").HasAttribute("disabled")));
        Button(page, "Folien", "Speichern").Click();

        page.WaitForAssertion(() => Assert.Equal(SpoolData.New("50", "Matt", 0, SpoolAmount.NotSet), Assert.Single(Spools.Created)));
    }

    [Fact]
    public void DuplicateMessageIsVisibleOnThePage()
    {
        AddFoils(Foil("50", "Matt"));
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        Button(page, "Folien", "Neue Folie").Click();
        page.WaitForAssertion(() => Field(page, "Folien", "Name"));
        Field(page, "Folien", "Name").Change("50");
        Field(page, "Folien", "Kategorie").Change("Matt");
        page.WaitForAssertion(() => Assert.False(Button(page, "Folien", "Speichern").HasAttribute("disabled")));

        Button(page, "Folien", "Speichern").Click();

        page.WaitForAssertion(() => Assert.Contains(Duplicate, Panel(page, "Folien").TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public void DeletingOnThePageAsksInADialog()
    {
        AddFoils(Foil("50", "Matt"), Foil("60", "Matt"));
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        page.WaitForAssertion(() => Button(page, "Folien", "50"));
        Button(page, "Folien", "50").Click();
        page.WaitForAssertion(() => Assert.Equal("50", Field(page, "Folien", "Name").GetAttribute("value")));
        Assert.Empty(page.FindAll(Dialog));

        page.FindAll("button").Single(button => button.TextContent.Trim() is "Löschen").Click();
        page.WaitForAssertion(() => Assert.Contains("50", page.Find(Dialog).TextContent, StringComparison.Ordinal));
        Assert.Empty(Spools.Deleted);

        Button(page.Find(Dialog), "Löschen").Click();
        page.WaitForAssertion(() => Assert.Equal(Foil("50", "Matt").Id, Assert.Single(Spools.Deleted).Id));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(-1, null)]
    public async Task SelectingAFoilFillsTheForm(int needAmount, int? expected)
    {
        using FoilEditorViewModel editor = CreateEditor();
        Assert.False(editor.IsEditing);

        await Select(editor, Foil("50 A", "Matt", 3, needAmount));

        Assert.True(editor.IsEditing);
        Assert.False(editor.IsNew);
        Assert.Equal(Foil("50 A", "Matt").Id, editor.SelectedId);
        Assert.Equal(("50 A", "Matt", 3, expected), (editor.Name, editor.Category, editor.Amount, editor.NeedAmount));
        await AssertCanExecute(editor.SaveCommand.CanExecute, true);
    }

    [Theory]
    [InlineData("50", "Matt", 0, null, true)]
    [InlineData("50", "Matt", 32766, 32766, true)]
    [InlineData("50", "Matt", 3, 0, true)]
    [InlineData("!50", "Matt", 3, 5, true)]
    [InlineData(null, "Matt", 3, 5, false)]
    [InlineData("", "Matt", 3, 5, false)]
    [InlineData("!?", "Matt", 3, 5, false)]
    [InlineData("A50", "Matt", 3, 5, false)]
    [InlineData("50", null, 3, 5, false)]
    [InlineData("50", " - ", 3, 5, false)]
    [InlineData("50", "Matt", null, 5, false)]
    [InlineData("50", "Matt", -1, 5, false)]
    [InlineData("50", "Matt", 32767, 5, false)]
    [InlineData("50", "Matt", 3, -1, false)]
    [InlineData("50", "Matt", 3, 32767, false)]
    public async Task InvalidFoilInputDisablesSaving(string? name, string? category, int? amount, int? needAmount, bool canSave)
    {
        using FoilEditorViewModel editor = CreateEditor();
        await editor.NewCommand.Execute();

        Fill(editor, name, category, amount, needAmount);

        await AssertCanExecute(editor.SaveCommand.CanExecute, canSave);
    }

    [Fact]
    public async Task InvalidFieldsAreExplainedButEmptyOnesAreNot()
    {
        using FoilEditorViewModel editor = CreateEditor();
        await editor.NewCommand.Execute();
        await WaitUntil(() => Errors(editor).All(string.IsNullOrEmpty));

        Fill(editor, "A50", "-", -1, 32767);

        await WaitUntil(() => Errors(editor).All(error => !string.IsNullOrEmpty(error)));
    }

    [Fact]
    public async Task SavingIsDisabledWithoutAnOpenForm()
    {
        using FoilEditorViewModel editor = CreateEditor();
        await AssertCanExecute(editor.SaveCommand.CanExecute, false);

        await Select(editor, Foil("50", "Matt"));
        await editor.CancelCommand.Execute();

        Assert.False(editor.IsEditing);
        Assert.Null(editor.SelectedId);
        await AssertCanExecute(editor.SaveCommand.CanExecute, false);
    }

    [Theory]
    [InlineData(null, -1)]
    [InlineData(0, -1)]
    [InlineData(4, 4)]
    public async Task CreatingAFoilStoresTheInputAndClosesTheForm(int? needAmount, int expected)
    {
        using FoilEditorViewModel editor = CreateEditor();
        await editor.NewCommand.Execute();
        Assert.True(editor.IsNew);
        Fill(editor, "50", "Matt", 3, needAmount);

        await editor.SaveCommand.Execute();

        Assert.Equal(Foil("50", "Matt", 3, expected), Assert.Single(Spools.Created));
        Assert.False(editor.IsEditing);
    }

    [Fact]
    public void SavingANewFoilExpandsItsCategory()
    {
        AddFoils(Foil("50", "Matt"), Foil("60", "Glanz"));
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        Assert.Empty(ExpandedPanels(page));

        CreateInPage(page, "70", "Matt");
        page.WaitForAssertion(() => Assert.Contains("Matt", Assert.Single(ExpandedPanels(page)), StringComparison.Ordinal));

        // A panel that was collapsed again must open for the next new foil.
        page.FindAll(".flare-accordion-panel__header").Single(header => header.TextContent.Contains("Matt", StringComparison.Ordinal)).Click();
        page.WaitForAssertion(() => Assert.Empty(ExpandedPanels(page)));
        CreateInPage(page, "80", "Matt");
        page.WaitForAssertion(() => Assert.Contains("80", Assert.Single(ExpandedPanels(page)), StringComparison.Ordinal));
    }

    private static void CreateInPage(IRenderedComponent<FoilEditor> page, string name, string category)
    {
        Button(page, "Folien", "Neue Folie").Click();
        Field(page, "Folien", "Name").Input(name);
        Field(page, "Folien", "Kategorie").Input(category);
        page.WaitForAssertion(() => Assert.False(Button(page, "Folien", "Speichern").HasAttribute("disabled")));
        Button(page, "Folien", "Speichern").Click();
    }

    private static string[] ExpandedPanels(IRenderedComponent<FoilEditor> page)
        => [.. page.FindAll(".flare-accordion-panel--expanded").Select(panel => panel.TextContent)];

    [Fact]
    public async Task CreatingADuplicateKeepsTheInput()
    {
        AddFoils(Foil("50", "Matt"));
        using FoilEditorViewModel editor = CreateEditor();
        await editor.NewCommand.Execute();
        Fill(editor, "50", "Matt", 9, 9);

        await editor.SaveCommand.Execute();

        AssertKept(editor, Duplicate, "50", "Matt", 9, 9);
        Assert.Equal(Foil("50", "Matt"), Assert.Single(Spools.Spools.Items));
    }

    [Fact]
    public async Task RenamingMovesTheFoil()
    {
        using FoilEditorViewModel editor = CreateEditor();
        await Select(editor, Foil("50", "Matt"));
        Fill(editor, "55", "Glanz", 3, 5);

        await editor.SaveCommand.Execute();

        Assert.Equal(Foil("55", "Glanz"), Assert.Single(Spools.Spools.Items));
        Assert.False(editor.IsEditing);
    }

    [Fact]
    public async Task RenamingToAnExistingFoilKeepsTheInput()
    {
        AddFoils(Foil("60", "Matt", 1));
        using FoilEditorViewModel editor = CreateEditor();
        await Select(editor, Foil("50", "Matt"));
        editor.Name = "60";

        await editor.SaveCommand.Execute();

        AssertKept(editor, Duplicate, "60", "Matt", 3, 5);
        Assert.Empty(Spools.Updated);
        Assert.Equal(2, Spools.Spools.Count);
    }

    [Fact]
    public async Task SavingUsesTheFoilAsSelected()
    {
        SpoolData selected = Foil("50", "Matt", 10);
        using FoilEditorViewModel editor = CreateEditor();
        await Select(editor, selected);
        editor.Amount = 12;

        AddFoils(Foil("50", "Matt", 7));
        await editor.SaveCommand.Execute();

        Assert.Equal(selected, Assert.Single(Spools.Updated).OldData);
        Assert.Equal(9, Assert.Single(Spools.Spools.Items).Amount.Value);
    }

    [Fact]
    public async Task ChangesFromOtherClientsKeepTheInput()
    {
        SpoolData foil = Foil("50", "Matt", 10);
        using FoilEditorViewModel editor = CreateEditor();
        await Select(editor, foil);
        editor.Amount = 12;

        Spools.Spools.Clear();
        await WaitUntil(() => editor.Groups.Count == 0);
        AddFoils(foil);
        await WaitUntil(() => editor.Groups.Count == 1);

        Assert.True(editor.IsEditing);
        Assert.Equal(12, editor.Amount);
    }

    [Fact]
    public async Task SavingADeletedFoilDoesNotRecreateIt()
    {
        SpoolData foil = Foil("50", "Matt");
        using FoilEditorViewModel editor = CreateEditor();
        await Select(editor, foil);
        editor.Amount = 8;

        Spools.Spools.RemoveKey(foil.Id);
        await editor.SaveCommand.Execute();

        AssertKept(editor, AlreadyDeleted, "50", "Matt", 8, 5);
        Assert.Empty(Spools.Spools.Items);
    }

    [Fact]
    public async Task RejectedChangeKeepsTheInput()
    {
        using FoilEditorViewModel editor = CreateEditor();
        await Select(editor, Foil("50", "Matt"));
        editor.Amount = 8;
        Spools.RejectRequests = true;

        await editor.SaveCommand.Execute();

        AssertKept(editor, Rejected, "50", "Matt", 8, 5);
    }

    [Fact]
    public async Task FailedFoilSaveCanBeRepeated()
    {
        using FoilEditorViewModel editor = CreateEditor();
        await Select(editor, Foil("50", "Matt"));
        editor.Amount = 8;
        Spools.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(async () => await editor.SaveCommand.Execute());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.True(editor.IsEditing);
        Assert.Equal(8, editor.Amount);

        Spools.RequestError = null;
        await AssertCanExecute(editor.SaveCommand.CanExecute, true);
        await editor.SaveCommand.Execute();
        Assert.Equal(8, Assert.Single(Spools.Spools.Items).Amount.Value);
    }

    [Fact]
    public async Task OnlyExistingFoilsCanBeDeleted()
    {
        using FoilEditorViewModel editor = CreateEditor();
        await AssertCanExecute(editor.RequestDeleteCommand.CanExecute, false);

        await editor.NewCommand.Execute();
        await AssertCanExecute(editor.RequestDeleteCommand.CanExecute, false);

        await Select(editor, Foil("50", "Matt"));
        await AssertCanExecute(editor.RequestDeleteCommand.CanExecute, true);
    }

    [Fact]
    public async Task DeletingRequiresConfirmation()
    {
        SpoolData foil = Foil("50", "Matt");
        using FoilEditorViewModel editor = CreateEditor();
        await Select(editor, foil);

        await editor.RequestDeleteCommand.Execute();
        Assert.True(editor.IsDeleteDialogOpen);
        Assert.Empty(Spools.Deleted);

        await editor.CancelDeleteCommand.Execute();
        Assert.False(editor.IsDeleteDialogOpen);
        Assert.True(editor.IsEditing);
        Assert.Empty(Spools.Deleted);

        await editor.RequestDeleteCommand.Execute();
        await editor.ConfirmDeleteCommand.Execute();
        Assert.False(editor.IsDeleteDialogOpen);
        Assert.False(editor.IsEditing);
        Assert.Equal(foil.Id, Assert.Single(Spools.Deleted).Id);
        Assert.Empty(Spools.Spools.Items);
    }

    [Fact]
    public async Task FailedDeletionKeepsTheForm()
    {
        using FoilEditorViewModel editor = CreateEditor();
        await Select(editor, Foil("50", "Matt"));
        await editor.RequestDeleteCommand.Execute();
        Spools.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(async () => await editor.ConfirmDeleteCommand.Execute());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.True(editor.IsEditing);
        Assert.Single(Spools.Spools.Items);
    }

    private FoilEditorViewModel CreateEditor() => new(Dispatcher, Spools);

    private async Task Select(FoilEditorViewModel editor, SpoolData foil)
    {
        AddFoils(foil);
        await editor.SelectCommand.Execute(new ReadySpoolModel(foil, Spools));
    }

    private static void Fill(FoilEditorViewModel editor, string? name, string? category, int? amount, int? needAmount)
    {
        editor.Name = name;
        editor.Category = category;
        editor.Amount = amount;
        editor.NeedAmount = needAmount;
    }

    private static void AssertKept(FoilEditorViewModel editor, string message, string name, string category, int amount, int needAmount)
    {
        Assert.Equal(message, editor.Message);
        Assert.True(editor.IsEditing);
        Assert.Equal((name, category, amount, needAmount), (editor.Name, editor.Category, editor.Amount, editor.NeedAmount));
    }

    private static string?[] Errors(FoilEditorViewModel editor)
        => [editor.NameError, editor.CategoryError, editor.AmountError, editor.NeedAmountError];

    private static string List(FoilEditorViewModel editor)
        => string.Join('|', editor.Groups.Select(group => $"{group.Name}:{string.Join(',', group.Foils.Select(foil => foil.Name.Value))}"));
}