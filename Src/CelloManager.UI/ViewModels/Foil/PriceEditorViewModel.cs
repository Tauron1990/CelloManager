using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using DynamicData;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

public sealed partial class PriceEditorViewModel : ViewModelBase
{
    private readonly ISpoolPriceManager _spoolPriceManager;

    public PriceEditorViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager, ISpoolPriceManager spoolPriceManager, InventoryImportSignal importSignal)
        : base(errorDispatcher)
    {
        _spoolPriceManager = spoolPriceManager;

        _categoriesHelper = spoolManager
                           .KnowenCategorys
                           .ObserveOnUserInterface()
                           .ToCollection()
                           .Select(SortCategories)
                           .ToProperty(this, t => t.Categories, [])
                           .DisposeWith(CompositeDisposable);
        _priceErrorHelper = this.WhenAnyValue(m => m.Price)
                                .Select(GetPriceError)
                                .ToProperty(this, t => t.PriceError)
                                .DisposeWith(CompositeDisposable);
        _lenghtErrorHelper = this.WhenAnyValue(m => m.Lenght)
                                 .Select(GetLenghtError)
                                 .ToProperty(this, t => t.LenghtError)
                                 .DisposeWith(CompositeDisposable);

        // There is no stream of prices, so an import requires a reload; otherwise saving would restore the old price.
        // Switch drops the answer for a category that is no longer selected.
        Observable.Switch(this.WhenAnyValue(m => m.SelectedCategory).Merge(importSignal.Imports.Select(_ => SelectedCategory)).Select(LoadPrice))
                  .Subscribe(ShowPrice)
                  .DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial IReadOnlyList<string> Categories { get; }

    [ObservableAsProperty]
    public partial string? PriceError { get; }

    [ObservableAsProperty]
    public partial string? LenghtError { get; }

    [Reactive]
    public partial string? SelectedCategory { get; set; }

    [Reactive]
    public partial double? Price { get; set; }

    [Reactive]
    public partial double? Lenght { get; set; }

    [Reactive]
    public partial bool IsLoading { get; private set; }

    [Reactive]
    public partial string? Message { get; private set; }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        if(SelectedCategory is not { } category || Price is not { } price || Lenght is not { } lenght)
        {
            return;
        }

        Message = null;
        try
        {
            await _spoolPriceManager.Update(PriceDefinition.New(PriceName.From(category), price, lenght)).ConfigureAwait(true);
            if(string.Equals(category, SelectedCategory, StringComparison.Ordinal))
            {
                Message = "Der Preis wurde gespeichert.";
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private IObservable<bool> CanSave()
        => this.WhenAnyValue(m => m.SelectedCategory).CombineLatest(this.WhenAnyValue(m => m.IsLoading),
            this.WhenAnyValue(m => m.Price),
            this.WhenAnyValue(m => m.Lenght),
            (category, isLoading, price, lenght) => category is not null
                                                 && !isLoading
                                                 && price is not null
                                                 && GetPriceError(price) is null
                                                 && lenght is not null
                                                 && GetLenghtError(lenght) is null);

    private IObservable<PriceDefinition?> LoadPrice(string? category)
    {
        Price = null;
        Lenght = null;
        Message = null;
        IsLoading = category is not null;
        if(category is null)
        {
            return Observable.Empty<PriceDefinition?>();
        }

        // An error must not leave the inner sequence, otherwise no further category would be loaded.
        return Observable.FromAsync(() => _spoolPriceManager.Find(PriceName.From(category)))
                         .Select(result => result is PriceDefinition definition ? definition : null)
                         .Catch((Exception error) =>
                                {
                                    ErrorDispatcher.Send(error);
                                    return Observable.Return<PriceDefinition?>(null);
                                });
    }

    private void ShowPrice(PriceDefinition? definition)
    {
        Price = definition?.Price.Value;
        Lenght = definition?.Lenght.Value;
        IsLoading = false;
    }

    private static string? GetPriceError(double? price)
        => price is null or >= 0 and < int.MaxValue ? null : "Der Preis darf nicht negativ oder zu groß sein.";

    private static string? GetLenghtError(double? lenght)
        => lenght is null or > 0 and < short.MaxValue ? null : $"Die Länge muss größer als 0 und kleiner als {short.MaxValue} sein.";

    private static IReadOnlyList<string> SortCategories(IReadOnlyCollection<SpoolCategory> categories)
        => [.. categories.OrderBy(category => category, ReadySpoolSorter.CategorySorter).Select(category => category.Value)];
}