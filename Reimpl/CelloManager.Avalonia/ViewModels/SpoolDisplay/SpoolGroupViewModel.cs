using System;
using System.Collections.ObjectModel;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.DataOperators;
using CelloManager.Core.Logic;
using DynamicData;
using ReactiveUI.Reactive;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.ViewModels.SpoolDisplay;

[Disposable]
public sealed partial class SpoolGroupViewModel : ViewModelBase, ITabInfoProvider, IDisposable
{
    [Dispose]
    private readonly IDisposable _subscription;
    private readonly ReadOnlyObservableCollection<SpoolViewModel> _spools;

    public SpoolGroupViewModel(SpoolCategory category, IConnectableCache<ReadySpoolModel, EntityId> spools, ErrorDispatcher errorDispatcher)
    {
        Title = category;

        _subscription = spools.Connect()
                              .SelectUpdate(m => new SpoolViewModel(m))
                              .ObserveOn(RxSchedulers.MainThreadScheduler)
                              .DisposeMany()
                              .SortAndBind(out _spools)
                              .DurableSubscribe(errorDispatcher);
    }


    public ReadOnlyObservableCollection<SpoolViewModel> Spools => _spools;

    public bool CanClose => false;

    public string Title { get; }
}