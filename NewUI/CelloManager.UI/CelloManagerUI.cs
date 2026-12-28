using CelloManager.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Reactive.Builder;

namespace CelloManager.UI;

public static class CelloManagerUI
{
    public static void Register(IServiceCollection collection)
    {
        collection.AddSingleton(SetupReactiveUI());
        collection.AddSingleton(sp => sp.GetRequiredService<IReactiveUIInstance>().MainThreadScheduler!);

        collection.AddScoped<DashboardViewModel>();
    }

    private static IReactiveUIInstance SetupReactiveUI()
    {
        ReactiveUIBuilder builder = RxAppBuilder.CreateReactiveUIBuilder();

        return builder.WithBlazorWasm().BuildApp();
    }
}