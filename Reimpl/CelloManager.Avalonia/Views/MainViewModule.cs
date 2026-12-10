using CelloManager.ViewModels.Editing;
using CelloManager.ViewModels.Importing;
using CelloManager.ViewModels.Orders;
using CelloManager.ViewModels.SpoolDisplay;
using CelloManager.Views.Editing;
using CelloManager.Views.Importing;
using CelloManager.Views.Orders;
using CelloManager.Views.SpoolDisplay;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;

namespace CelloManager.Views;

public sealed class MainViewModule : IViewModule
{
    public void RegisterViews(DefaultViewLocator locator)
    {
        locator.CreateMappingBuilder()
               .Map<SpoolDisplayViewModel, SpoolDisplayView>()
               .Map<SpoolGroupViewModel, SpoolGroupView>()
               .Map<EditTabViewModel, EditTabView>()
               .Map<NewSpoolEditorViewModel, NewSpoolEditorView>()
               .Map<ModifySpoolEditorViewModel, SpoolEditorView>()
               .Map<EditSpoolGroupViewModel, EditSpoolGroupView>()
               .Map<OrderDisplayViewModel, OrderDisplayView>()
               .Map<ImportViewModel, ImportView>()
               .Map<OrderDisplayListViewModel, OrderDisplayListView>();
    }

    public static void Config(IServiceCollection collection)
    {
        collection.AddSingleton<IViewLocator, DefaultViewLocator>();

        collection.AddTransient<SpoolDisplayView>();
        // .AddTransient<SpoolGroupView>()
        // .AddTransient<EditTabView>()
        // .AddTransient<NewSpoolEditorView>()
        // .AddTransient<SpoolEditorView>()
        // .AddTransient<EditSpoolGroupView>()
        // .AddTransient<OrderDisplayView>()
        // .AddTransient<ImportView>()
        // .AddTransient<OrderDisplayListView>();
    }
}