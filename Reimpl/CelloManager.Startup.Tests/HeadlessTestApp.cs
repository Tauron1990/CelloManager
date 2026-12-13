using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using CelloManager.Views;
using Material.Styles.Themes;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive.Builder;

[assembly: AvaloniaTestApplication(typeof(CelloManager.Startup.Tests.HeadlessTestAppBuilder))]

namespace CelloManager.Startup.Tests;

public static class HeadlessTestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<HeadlessTestApp>()
                     .UseHeadless(new AvaloniaHeadlessPlatformOptions())
                     .UseReactiveUI(b =>
                                    {
                                        b.CurrentMutable.Register<IViewLocator>(() => new DefaultViewLocator());
                                        b.WithViewModule<MainViewModule>();
                                    });
}

public sealed class HeadlessTestApp : Application
{
    private readonly IServiceProvider _serviceProvider = new ServiceCollection().BuildServiceProvider();

    public override void Initialize() => Styles.Add(new MaterialTheme(_serviceProvider));
}
