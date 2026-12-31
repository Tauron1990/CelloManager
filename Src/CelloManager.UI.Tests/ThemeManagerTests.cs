// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Flare.Abstractions;
using Flare.Abstractions.Tokens;
using Flare.Extensions;
using Flare.Theme.FluentUI2;
using Flare.Theme.MaterialDesign3;
using Flare.Theme.MaterialDesign3.Tokens;
using Flare.Theme.MaterialDesign3Expressive;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class ThemeManagerTests : EditorTestContext
{
    public ThemeManagerTests()
    {
        Services.AddFlareTheme(new FluentUI2Theme());
        Services.AddFlareTheme(new MaterialDesign3Theme());
    }

    private IThemeService Theme => Services.GetRequiredService<IThemeService>();

    [Fact]
    public async Task EveryRegisteredThemeCanBeSelected()
    {
        IRenderedComponent<Options> page = OpenPage();

        Assert.Equal(Theme.Themes.Select(theme => theme.DisplayName).Order(), (await Choices(page, "Theme")).Order());
        await Choose(page, "Theme", "Fluent UI 2");

        page.WaitForAssertion(() => Assert.Equal(FluentUI2Theme.ThemeId, Theme.CurrentTheme.Id));
    }

    [Fact]
    public async Task OnlyPalettesOfTheThemeAreOfferedWithTheirColor()
    {
        await Theme.SetThemeAsync(FluentUI2Theme.ThemeId);
        await Theme.SetPaletteAsync(Fluent2Palettes.BlueId);
        await Theme.SetModeAsync(ThemeMode.Light);
        IRenderedComponent<Options> page = OpenPage();

        Assert.Equal(Fluent2Palettes.All.Select(palette => palette.Name), await Choices(page, "Palette"));
        foreach (Palette palette in Fluent2Palettes.All)
        {
            Assert.Contains(palette.Light.Primary, page.Markup, StringComparison.OrdinalIgnoreCase);
        }

        await Choose(page, "Palette", Fluent2Palettes.Excel.Name);
        page.WaitForAssertion(() => Assert.Equal(Fluent2Palettes.ExcelId, Theme.CurrentPalette.Id));
    }

    [Theory]
    [InlineData("Material Design 3", Md3Palettes.GreenId)]
    [InlineData("Fluent UI 2", Fluent2Palettes.BlueId)]
    public async Task ThemeChangeKeepsOnlyAMatchingPalette(string theme, string expected)
    {
        await Theme.SetPaletteAsync(Md3Palettes.GreenId);
        IRenderedComponent<Options> page = OpenPage();

        await Choose(page, "Theme", theme);

        page.WaitForAssertion(() =>
                              {
                                  Assert.Equal(theme, Theme.CurrentTheme.DisplayName);
                                  Assert.Equal(expected, Theme.CurrentPalette.Id);
                              });
    }

    [Theory]
    [InlineData("System", ThemeMode.Auto)]
    [InlineData("Hell", ThemeMode.Light)]
    [InlineData("Dunkel", ThemeMode.Dark)]
    [InlineData("Hoher Kontrast", ThemeMode.HighContrast)]
    public async Task BrightnessCanBeSelected(string label, ThemeMode expected)
    {
        await Theme.SetModeAsync(expected == ThemeMode.Light ? ThemeMode.Dark : ThemeMode.Light);
        IRenderedComponent<Options> page = OpenPage();

        await ModeButton(page, label).ClickAsync();

        page.WaitForAssertion(() => Assert.Equal(label, SelectedMode(page)));
        Assert.Equal(expected, Theme.Mode);

        // A second click must not remove the selection.
        await ModeButton(page, label).ClickAsync();
        Assert.Equal(expected, Theme.Mode);
        Assert.Equal(label, SelectedMode(page));
    }

    [Fact]
    public async Task FieldsFollowChangesFromOutside()
    {
        IRenderedComponent<Options> page = OpenPage();

        await page.InvokeAsync(async () =>
                               {
                                   await Theme.SetThemeAsync(FluentUI2Theme.ThemeId);
                                   await Theme.SetPaletteAsync(Fluent2Palettes.TeamsId);
                                   await Theme.SetModeAsync(ThemeMode.Dark);
                               });

        page.WaitForAssertion(() =>
                              {
                                  Assert.Contains("Fluent UI 2", Field(page, "Theme").TextContent, StringComparison.Ordinal);
                                  Assert.Contains(Fluent2Palettes.Teams.Name, Field(page, "Palette").TextContent, StringComparison.Ordinal);
                                  Assert.Equal("Dunkel", SelectedMode(page));
                              });
    }

    [Fact]
    public async Task FailureIsReported()
    {
        IRenderedComponent<Options> page = OpenPage();
        Theme.OnThemeChanged += () => throw new InvalidOperationException("Theme defekt");

        ErrorMessage error = await ReportedError(() => ModeButton(page, "Dunkel").ClickAsync());

        Assert.Equal("Theme defekt", error.Message);
    }

    private IRenderedComponent<Options> OpenPage() => Render<Options>(parameters => parameters.Add(options => options.Tab, "theme"));

    private static async Task<IReadOnlyList<string>> Choices(IRenderedComponent<Options> page, string label)
    {
        await Field(page, label).ClickAsync();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("[role=option]")));
        return [.. page.FindAll("[role=option]").Select(option => option.TextContent.Trim())];
    }

    private static async Task Choose(IRenderedComponent<Options> page, string label, string choice)
    {
        if(page.FindAll("[role=option]").Count == 0)
        {
            await Choices(page, label);
        }

        await page.FindAll("[role=option]").Single(option => option.TextContent.Trim() == choice).ClickAsync();
    }

    // Flare names a select through aria-labelledby instead of a label element.
    private static IElement Field(IRenderedComponent<Options> page, string label)
        => Assert.Single(page.FindAll("[role=combobox]"), box => page.Find($"[id='{box.GetAttribute("aria-labelledby")}']").TextContent.Trim() == label);

    private static IElement ModeButton(IRenderedComponent<Options> page, string label)
        => Assert.Single(page.FindAll("button"), button => button.TextContent.Trim() == label);

    private static string SelectedMode(IRenderedComponent<Options> page)
        => Assert.Single(page.FindAll("button[aria-pressed=true], button[aria-checked=true]")).TextContent.Trim();
}
