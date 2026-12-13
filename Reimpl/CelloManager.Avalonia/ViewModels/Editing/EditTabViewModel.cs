using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;
using DynamicData;
using DynamicData.Alias;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;

namespace CelloManager.ViewModels.Editing;

public sealed partial class EditTabViewModel : ViewModelBase, ITabInfoProvider, IActivatableViewModel, IDisposable
{
    private readonly SpoolManager _spoolManager;
    private readonly SpoolPriceManager _priceManager;
    private readonly ErrorDispatcher _errorDispatcher;
    private readonly SerialDisposableSubject<ViewModelBase?> _currentEditorModelSubject = new(initial: null);

    public EditTabViewModel(SpoolManager spoolManager, SpoolPriceManager priceManager, ErrorDispatcher errorDispatcher)
    {
        _spoolManager = spoolManager;
        _priceManager = priceManager;
        _errorDispatcher = errorDispatcher;
        this.WhenActivated(Init);

        _currentEditorModelHelper = _currentEditorModelSubject
                             .ObserveOn(RxSchedulers.MainThreadScheduler)
                             .ToProperty(this, m => m.CurrentEditorModel);
    }
    
    private IEnumerable<IDisposable> Init()
    {
        CurrentSelected = null;

        yield return _spoolManager.CurrentSpools
                                 .Select(s => new EditorSpoolGroup(s.Key, s.Cache, _errorDispatcher))
                                 .DisposeMany()
                                 .ObserveOn(RxSchedulers.MainThreadScheduler)
                                 .Bind(out ReadOnlyObservableCollection<EditorSpoolGroup> groups)
                                 .DurableSubscribe(_errorDispatcher);

        SpoolGroups = groups;

        yield return this.WhenAny(m => m.CurrentSelected, c => c.Value)
                         .Select(o => o switch
                          {
                              EditorSpoolGroup group =>
                                  EditSpoolGroupViewModel.Create(
                                      group.Spools,
                                      _spoolManager,
                                      model => CurrentSelected = model,
                                      _priceManager,
                                      group.CategoryName,
                                      _errorDispatcher),

                              ReadySpoolModel spoolModel => ModifySpoolEditorViewModel.Create(spoolModel, _spoolManager, _errorDispatcher),
                              _ => null,
                          })
                         .ObserveOn(RxSchedulers.MainThreadScheduler)
                         .NotNull()
                         .DurableSubscribe(_errorDispatcher, _currentEditorModelSubject);

        yield return Disposable.Create(this, self => self._currentEditorModelSubject.OnNext(value: null));
    }

    [ReactiveCommand]
    private void NewSpool() => _currentEditorModelSubject.OnNext(new NewSpoolEditorViewModel(_spoolManager, _errorDispatcher));
    
    [Reactive]
    public partial ReadOnlyObservableCollection<EditorSpoolGroup>? SpoolGroups { get; private set; }
    
    [Reactive]
    public partial object? CurrentSelected { get; set; }

    [ObservableAsProperty]
    public partial ViewModelBase? CurrentEditorModel { get; }

    ViewModelActivator IActivatableViewModel.Activator { get; } = new();

    public void Dispose()
    {
        _currentEditorModelSubject.Dispose();
        _currentEditorModelHelper?.Dispose();
        _newSpoolCommand?.Dispose();
        ((IActivatableViewModel)this).Activator.Dispose();
    }

    public string Title => "Beabeiten";

    public bool CanClose => true;
}