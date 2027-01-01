// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using Flare.Components;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The selection of the types of finishing in the dialog of a job.</summary>
public sealed class JobFinishingFormTests : JobTestContext
{
    private const string Label = "Weiterverarbeitung (freiwillig)";
    private const string NoEntries = "Die Einträge werden in den Optionen angelegt.";
    private const string Missing = "Nicht mehr in der Liste:";
    private const string Limit = "Mehr als 10 Einträge sind nicht möglich.";
    private static readonly DateTimeOffset Done = new(2027, 1, 7, 9, 0, 0, TimeSpan.Zero);

    public JobFinishingFormTests() => AddFoils(Foil("50", "Matt"));

    [Fact]
    public async Task SelectedEntriesAreSavedInTheOrderOfTheList()
    {
        Publish("Arbeit C", "Arbeit A", "Arbeit B");
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", Part()));
        IElement combobox = Combobox(page);
        string text = Text(Parts(page)[0]);
        Assert.InRange(text.IndexOf("Bogenzahl", StringComparison.Ordinal), 0, text.IndexOf(Label, StringComparison.Ordinal));

        await combobox.ClickAsync();
        page.WaitForAssertion(() => Assert.Equal(["Arbeit C", "Arbeit A", "Arbeit B"], Options(page).Select(Text)));
        await Options(page)[2].ClickAsync();
        await Options(page)[0].ClickAsync();
        AssertSelected(page, 0, "Arbeit C", "Arbeit B");
        await Save(page);

        Assert.Equal(["Arbeit C", "Arbeit B"], Saved().Entries);
    }

    [Fact]
    public async Task SelectionIsOptionalAndBelongsToItsPart()
    {
        Publish("A", "B");
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", Part(), Part()));

        await Select(page, 1, "B");
        await Save(page);

        Assert.Equal([[], ["B"]], Assert.Single(Jobs.Updated).Job.Parts.Select(part => part.Finishing.Entries));
    }

    [Fact]
    public async Task EmptyListRefersToTheOptions()
    {
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", Part()));

        Assert.Contains(NoEntries, Text(Parts(page)[0]), StringComparison.Ordinal);
        Assert.Empty(page.FindComponents<FlareMultiSelect<string>>());

        Publish("A");
        page.WaitForAssertion(() => Assert.DoesNotContain(NoEntries, Text(Parts(page)[0]), StringComparison.Ordinal));
        Assert.Equal(["A"], Assert.Single(page.FindComponents<FlareMultiSelect<string>>()).Instance.Items);
        await Save(page);
        Assert.Empty(Saved().Entries);
    }

    /// <summary>The part keeps its text, although the list has become empty.</summary>
    [Fact]
    public async Task SelectionStaysVisibleWithoutAList()
    {
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", With("Arbeit X")));

        AssertSelected(page, 0, "Arbeit X");
        Assert.Contains($"{Missing} Arbeit X", Text(Parts(page)[0]), StringComparison.Ordinal);
        Assert.Contains(NoEntries, Text(Parts(page)[0]), StringComparison.Ordinal);

        await RemoveChip(page, 0, "Arbeit X");
        page.WaitForAssertion(() => Assert.Empty(page.FindComponents<FlareMultiSelect<string>>()));
        await Save(page);
        Assert.Empty(Saved().Entries);
    }

    [Fact]
    public async Task EntryRemovedWhileTheDialogIsOpenStaysSelectedAndIsNamed()
    {
        Publish("A", "B", "C");
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", With("A", "B")));
        Assert.DoesNotContain(Missing, Text(Parts(page)[0]), StringComparison.Ordinal);

        Publish("C", "B", "A neu");

        page.WaitForAssertion(() => Assert.Contains($"{Missing} A", Text(Parts(page)[0]), StringComparison.Ordinal));
        AssertSelected(page, 0, "A", "B");
        await Save(page);
        Assert.Equal(["A", "B"], Saved().Entries);
    }

    /// <summary>Only a change of the selection brings the entries into the current order.</summary>
    [Fact]
    public async Task MissingEntriesStandBehindTheOthersAfterAChange()
    {
        Publish("C", "B", "A");
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", With("Y", "A", "X", "B")));
        Assert.Contains($"{Missing} Y, X", Text(Parts(page)[0]), StringComparison.Ordinal);
        await Field(page, Parts(page)[0], "Bogenzahl").InputAsync("7");
        AssertSelected(page, 0, "Y", "A", "X", "B");

        await Select(page, 0, "Y", "A", "X", "B", "C");

        AssertSelected(page, 0, "C", "B", "A", "Y", "X");
        await Save(page);
        Assert.Equal(["C", "B", "A", "Y", "X"], Saved().Entries);
    }

    [Fact]
    public async Task DeselectedMissingEntryCannotBeSelectedAgain()
    {
        Publish("A");
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", With("X", "A")));

        await RemoveChip(page, 0, "X");

        AssertSelected(page, 0, "A");
        page.WaitForAssertion(() => Assert.DoesNotContain(Missing, Text(Parts(page)[0]), StringComparison.Ordinal));
        Assert.Equal(["A"], page.FindComponent<FlareMultiSelect<string>>().Instance.Items);
        await Save(page);
        Assert.Equal(["A"], Saved().Entries);
    }

    [Fact]
    public async Task EleventhEntryCannotBeSelectedAndTheLimitIsNamed()
    {
        string[] entries = [.. Enumerable.Range(1, 11).Select(number => $"Arbeit {number}")];
        Publish(entries);
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", With(entries[..9])));
        Assert.DoesNotContain(Limit, Text(Parts(page)[0]), StringComparison.Ordinal);

        await Combobox(page).ClickAsync();
        page.WaitForAssertion(() => Assert.Equal(11, Options(page).Count));
        await Options(page)[9].ClickAsync();
        page.WaitForAssertion(() => Assert.Contains(Limit, Text(Parts(page)[0]), StringComparison.Ordinal));
        await Options(page)[10].ClickAsync();

        AssertSelected(page, 0, entries[..10]);
        await Save(page);
        Assert.Equal(entries[..10], Saved().Entries);
    }

    [Fact]
    public async Task CompletedPartIsLockedAndNamesNoMissingEntry()
    {
        Publish("A");
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", With("X") with { Completed = Done }, With("A")));

        IReadOnlyList<IRenderedComponent<FlareMultiSelect<string>>> selects = page.FindComponents<FlareMultiSelect<string>>();
        Assert.Equal([true, false], selects.Select(select => select.Instance.Disabled));
        AssertSelected(page, 0, "X");
        Assert.DoesNotContain(Missing, Text(Parts(page)[0]), StringComparison.Ordinal);

        await Field(page, Parts(page)[1], "Bogenzahl").InputAsync("7");
        await Save(page);
        Assert.Equal(["X"], Saved().Entries);
    }

    [Fact]
    public async Task NothingIsCalledMissingBeforeTheListIsLoaded()
    {
        Jobs.SendsFinishing = false;
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", With("A")));
        await Task.Delay(50, TestContext.Current.CancellationToken);

        AssertSelected(page, 0, "A");
        Assert.True(page.FindComponent<FlareMultiSelect<string>>().Instance.Disabled);
        Assert.DoesNotContain(Missing, Text(Parts(page)[0]), StringComparison.Ordinal);
        Assert.DoesNotContain(NoEntries, Text(Parts(page)[0]), StringComparison.Ordinal);
        await Save(page);
        Assert.Equal(["A"], Saved().Entries);
    }

    private static JobPart With(params string[] entries) => Part() with { Finishing = new FinishingList([.. entries]) };

    private void Publish(params string[] entries) => Jobs.CurrentFinishing.OnNext(new FinishingList([.. entries]));

    private FinishingList Saved() => Assert.Single(Jobs.Updated).Job.Parts[0].Finishing;

    private async Task<IRenderedComponent<JobsPage>> OpenEdit(Job job)
    {
        Jobs.Publish(job);
        IRenderedComponent<JobsPage> page = OpenPage();
        page.WaitForAssertion(() => Assert.NotEmpty(Rows(Open(page))));
        await SelectAction(page, Rows(Open(page))[0], "Bearbeiten");
        Dialog(page, EditTitle);
        page.WaitForAssertion(() => Assert.Equal(job.Parts.Count, Parts(page).Count));
        page.WaitForAssertion(() => Assert.Contains("Weiterverarbeitung", Text(Parts(page)[0]), StringComparison.Ordinal));
        return page;
    }

    private static IReadOnlyList<IElement> Parts(IRenderedComponent<JobsPage> page)
        => [.. Dialog(page, EditTitle).QuerySelectorAll("[role=group][aria-label^='Teil ']")];

    /// <summary>The control of the first part, found by its label like a screen reader does.</summary>
    private static IElement Combobox(IRenderedComponent<JobsPage> page)
    {
        IElement part = Parts(page)[0];
        IElement combobox = part.QuerySelectorAll("[role=combobox]").Single(candidate => candidate.GetAttribute("aria-labelledby") is { } id
                                                                                       && part.QuerySelector($"[id='{id}']")?.TextContent.Trim() == Label);
        return combobox;
    }

    private static IReadOnlyList<IElement> Options(IRenderedComponent<JobsPage> page) => page.FindAll("[role=listbox] [role=option]");

    private static Task Select(IRenderedComponent<JobsPage> page, int index, params string[] entries)
        => page.InvokeAsync(() => page.FindComponents<FlareMultiSelect<string>>()[index].Instance.ValuesChanged.InvokeAsync(entries));

    private static async Task RemoveChip(IRenderedComponent<JobsPage> page, int part, string entry)
        => await Parts(page)[part].QuerySelectorAll(".flare-multiselect__chip").Single(chip => Text(chip).StartsWith(entry, StringComparison.Ordinal)).QuerySelector("button")!.ClickAsync();

    private static void AssertSelected(IRenderedComponent<JobsPage> page, int index, params string[] expected)
        => page.WaitForAssertion(() =>
                                 {
                                     Assert.Equal(expected, page.FindComponents<FlareMultiSelect<string>>()[index].Instance.Values);
                                     Assert.Equal(expected, page.FindComponents<FlareMultiSelect<string>>()[index].FindAll(".flare-multiselect__chip > span").Select(chip => chip.TextContent.Trim()));
                                 });

    private static async Task Save(IRenderedComponent<JobsPage> page)
    {
        page.WaitForAssertion(() => Assert.False(Button(Dialog(page, EditTitle), "Speichern").HasAttribute("disabled")));
        await Button(Dialog(page, EditTitle), "Speichern").ClickAsync();
        AssertClosed(page, EditTitle);
    }
}
