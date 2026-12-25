using Flare.Abstractions.Tokens;
using Flare.Extensions;
using Flare.Theme.FluentUI2;
using Flare.Theme.MaterialDesign3;
using Flare.Theme.MaterialDesign3.Tokens;
using Flare.Theme.MaterialDesign3Expressive;
using Flare.Theme.VisualStudio;

namespace CelloManager.UI.Hosting.Client;

public static class UITheming
{
    public static void Register(IServiceCollection collection)
    {
        collection.AddFlare(
            opts =>
            {
                opts.DefaultTheme = new MaterialDesign3ExpressiveTheme();
                opts.DefaultPalette = Md3Palettes.Teal;
                opts.DefaultMode = ThemeMode.Auto;
            });

        collection.AddFlareTheme(new FluentUI2Theme());
        collection.AddFlareTheme(new MaterialDesign3Theme());
        collection.AddFlareTheme(new VisualStudioTheme());
    }
}