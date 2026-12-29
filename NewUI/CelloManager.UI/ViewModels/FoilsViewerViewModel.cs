using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels;

public sealed partial class FoilsViewerViewModel : ViewModelBase
{
    public FoilsViewerViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager)
        : base(errorDispatcher)
    {
        // The inline update keeps the view model whose command is still running when its own booking arrives.
        _categoriesHelper = spoolManager
                           .CurrentSpools
                           .TransformWithInlineUpdate(model => new FoilViewModel(model, errorDispatcher), (foil, model) => foil.Update(model))
                           .DisposeMany()
                           .ToCollection()
                           .Select(GroupByCategory)
                           .ToProperty(this, t => t.Categories, initialValue: [])
                           .DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial IReadOnlyList<FoilCategoryModel> Categories { get; }

    [Reactive]
    public partial string? SelectedCategory { get; set; }

    private static IReadOnlyList<FoilCategoryModel> GroupByCategory(IReadOnlyCollection<FoilViewModel> foils)
        =>
        [
            .. foils
              .GroupBy(foil => foil.Model.Category)
              .OrderBy(group => group.Key, ReadySpoolSorter.CategorySorter)
              .Select(group => new FoilCategoryModel(group.Key.Value, [.. group.OrderBy(foil => foil.Model, ReadySpoolSorter.ModelSorter)])),
        ];
}
