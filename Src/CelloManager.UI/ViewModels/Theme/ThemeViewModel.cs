using System.Reactive.Disposables;
using ColloManager.Services;
using Flare.Abstractions;
using Flare.Abstractions.Tokens;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Theme;

/// <summary>Edits the theme selection of Flare, which applies every change at once and stores it in the browser.</summary>
public sealed partial class ThemeViewModel : ViewModelBase
{
    private readonly IThemeService _themeService;

    public ThemeViewModel(ErrorDispatcher errorDispatcher, IThemeService themeService)
        : base(errorDispatcher)
    {
        _themeService = themeService;
        Themes = [.. themeService.Themes.Select(CreateTheme)];
        Theme = CreateTheme(themeService.CurrentTheme);
        Palettes = CreatePalettes();
        Palette = CreatePalette(themeService.CurrentPalette);
        Mode = themeService.Mode;

        themeService.OnThemeChanged += Refresh;
        Disposable.Create(() => themeService.OnThemeChanged -= Refresh).DisposeWith(CompositeDisposable);
    }

    public static IReadOnlyList<ThemeModeModel> Modes { get; } =
    [
        new(ThemeMode.Auto, "System"),
        new(ThemeMode.Light, "Hell"),
        new(ThemeMode.Dark, "Dunkel"),
        new(ThemeMode.HighContrast, "Hoher Kontrast"),
    ];

    public IReadOnlyList<ThemeModel> Themes { get; }

    [Reactive]
    public partial ThemeModel Theme { get; private set; }

    /// <summary>The palettes that belong to the current theme.</summary>
    [Reactive]
    public partial IReadOnlyList<PaletteModel> Palettes { get; private set; }

    [Reactive]
    public partial PaletteModel Palette { get; private set; }

    [Reactive]
    public partial ThemeMode Mode { get; private set; }

    /// <summary>Changes the theme and replaces a palette that does not belong to it.</summary>
    public Task SelectTheme(ThemeModel? theme)
        => theme is null
            ? Task.CompletedTask
            : Apply(async () =>
                    {
                        await _themeService.SetThemeAsync(theme.Id).ConfigureAwait(true);

                        ITheme current = _themeService.CurrentTheme;
                        if(current.Palettes.All(palette => !IsCurrent(palette)))
                        {
                            await _themeService.SetPaletteAsync(current.DefaultPaletteId).ConfigureAwait(true);
                        }
                    });

    public Task SelectPalette(PaletteModel? palette)
        => palette is null ? Task.CompletedTask : Apply(() => _themeService.SetPaletteAsync(palette.Id));

    public Task SelectMode(ThemeMode? mode)
        => mode is null ? Task.CompletedTask : Apply(() => _themeService.SetModeAsync(mode.Value));

    private async Task Apply(Func<Task> change)
    {
        // An escaping exception would end in Blazor's unhandled error UI.
        try
        {
            await change().ConfigureAwait(true);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
            await Refresh().ConfigureAwait(true);
        }
    }

    private Task Refresh()
    {
        Theme = CreateTheme(_themeService.CurrentTheme);
        Palettes = CreatePalettes();
        Palette = CreatePalette(_themeService.CurrentPalette);
        Mode = _themeService.Mode;
        return Task.CompletedTask;
    }

    private bool IsCurrent(Palette palette) => string.Equals(palette.Id, _themeService.CurrentPalette.Id, StringComparison.Ordinal);

    private IReadOnlyList<PaletteModel> CreatePalettes() => [.. _themeService.CurrentTheme.Palettes.Select(CreatePalette)];

    private PaletteModel CreatePalette(Palette palette)
        => new(palette.Id, palette.Name, (_themeService.IsDark ? palette.Dark : palette.Light).Primary);

    private static ThemeModel CreateTheme(ITheme theme) => new(theme.Id, theme.DisplayName);
}
