using System;
using System.Collections.ObjectModel;
using System.Reactive.Linq;
using CelloManager.Core.Logic;
using DynamicData;
using DynamicData.Alias;
using ReactiveUI.Reactive;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.ViewModels.SpoolDisplay;

[Disposable]
public sealed partial class SpoolDisplayViewModel : ViewModelBase, ITabInfoProvider
{
    [Dispose]
    private readonly IDisposable _subscription;

    public SpoolDisplayViewModel(SpoolManager manager)
    {
        _subscription = manager.CurrentSpools
                               .Select(g => new SpoolGroupViewModel(g.Key, g.Cache))
                               .DisposeMany()
                               .Select(m => TabViewModel.Create(m, tabs: null))
                               .ObserveOn(RxSchedulers.MainThreadScheduler)
                               .SortAndBind(out ReadOnlyObservableCollection<TabViewModel> observableCollection)
                               .Subscribe();

        Groups = observableCollection;
    }

    public ReadOnlyObservableCollection<TabViewModel> Groups { get; }

    public string Title => "Rollen";
    public bool CanClose => false;
}