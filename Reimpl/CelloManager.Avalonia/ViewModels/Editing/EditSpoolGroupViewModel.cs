using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reactive.Linq;
using System.Threading.Tasks;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;
using DynamicData.Kernel;
using JetBrains.Annotations;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;

namespace CelloManager.ViewModels.Editing;

public sealed partial class EditSpoolGroupViewModel : ViewModelBase, IActivatableViewModel
{
    private readonly Action<ReadySpoolModel> _modelSelected;
    private readonly SpoolManager _spoolManager;
    private readonly SpoolPriceManager _priceManager;
    private readonly SpoolCategory _category;
    private readonly ErrorDispatcher _errorDispatcher;
    private PriceDefinition? _start;

    private EditSpoolGroupViewModel(
        ReadOnlyObservableCollection<ReadySpoolModel> spools, Action<ReadySpoolModel> modelSelected,
        SpoolManager spoolManager, SpoolPriceManager priceManager, SpoolCategory category, ErrorDispatcher errorDispatcher)
    {
        _modelSelected = modelSelected;
        _spoolManager = spoolManager;
        _priceManager = priceManager;
        _category = category;
        _errorDispatcher = errorDispatcher;
        Spools = spools;

        this.WhenActivated(Init);

        Optional<PriceDefinition> potentialPrice = priceManager.Find(category);
        potentialPrice.IfHasValue(
                           def =>
                           {
                               _start = def;
                               Lenght = def.Lenght;
                               Price = def.Price;
                           })
                      .Else(
                           () =>
                           {
                               _start = null;
                               Lenght = -1;
                               Price = -1;
                           });
        
    }
    
    public IEnumerable<ReadySpoolModel> Spools { get; }

    [Reactive]
    public partial double Price { get; set; }

    [Reactive]
    public partial double Lenght { get; set; }

    [Reactive]
    public partial ReadySpoolModel? Selected { get; [UsedImplicitly]set; }

    public ViewModelActivator Activator { get; } = new();
    
    private IEnumerable<IDisposable> Init()
    {
        Selected = null;

        yield return this.WhenAnyValue(m => m.Selected).NotNull().DurableSubscribe(_errorDispatcher, _modelSelected);

        yield return this.WhenAnyValue(m => m.Lenght, m => m.Price)
                         .Where(values => values is { Property1: > -2, Property2: > -2 })
                         .Throttle(TimeSpan.FromSeconds(1))
                         .Select(values => PriceDefinition.New(_category, values.Property2, values.Property1))
                         .StartWith(_start)
                         .DistinctUntilChanged()
                         .SelectMany(_priceManager.Update)
                         .DurableSubscribe(_errorDispatcher);
    }
    
    [ReactiveCommand]
    private Task DeleteAllImpl()
    {
        return Task.Run(() =>
                 {
                     foreach (ReadySpoolModel model in Spools)
                     {
                         _spoolManager.Delete(model);
                     }
                 });
    }

    public static ViewModelBase Create(
        ReadOnlyObservableCollection<ReadySpoolModel> spools, SpoolManager manager, Action<ReadySpoolModel> modelSelected, 
        SpoolPriceManager priceManager, SpoolCategory category, ErrorDispatcher errorDispatcher)
        => new EditSpoolGroupViewModel(spools, modelSelected, manager, priceManager, category, errorDispatcher);
}