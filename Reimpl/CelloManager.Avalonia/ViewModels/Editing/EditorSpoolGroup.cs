using System;
using System.Collections.ObjectModel;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;
using DynamicData;
using ReactiveUI.Reactive;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.ViewModels.Editing;

[Disposable]
public sealed partial class EditorSpoolGroup : ViewModelBase
{
    [Dispose]
    private readonly IDisposable _subscription;

    public EditorSpoolGroup(SpoolCategory categoryName, 
        IObservableCache<ReadySpoolModel, EntityId> spools, 
        ErrorDispatcher errorDispatcher)
    {
        CategoryName = categoryName;
        _subscription = spools
                       .Connect()
                       .ObserveOn(RxSchedulers.MainThreadScheduler)
                       .SortAndBind(out ReadOnlyObservableCollection<ReadySpoolModel> list, ReadySpoolSorter.ModelSorter)
                       .DurableSubscribe(errorDispatcher);
        Spools = list;
    }

    public SpoolCategory CategoryName { get; }

    public ReadOnlyObservableCollection<ReadySpoolModel> Spools { get; }
}