using System.Collections.ObjectModel;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;
using DynamicData;
using JetBrains.Annotations;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.ViewModels.Editing;

[Disposable]
public partial class SpoolEditorViewModelBase : ViewModelBase
{
    [Dispose]
    protected readonly CompositeDisposable Subscriptions = new();

    public SpoolEditorViewModelBase(SpoolManager manager, ErrorDispatcher errorDispatcher)
    {
        manager.KnowenCategorys
               .Transform(sc => sc.ToString())
               .ObserveOn(RxSchedulers.MainThreadScheduler)
               .Bind(out ReadOnlyObservableCollection<string> categorys)
               .DurableSubscribe(errorDispatcher)
               .DisposeWith(Subscriptions);

        KnowenCategorys = categorys;
        
        this.WhenAnyValue(m => m.Category)
            .DurableSubscribe(errorDispatcher,
                 nc =>
                       {
                           if (!string.IsNullOrWhiteSpace(nc) && KnowenCategorys.Contains(nc))
                           {
                               PopupSelection = KnowenCategorys.IndexOf(nc);
                           }
                           else
                           {
                               PopupSelection = null;
                           }
                       })
            .DisposeWith(Subscriptions);

        this.WhenAnyValue(m => m.PopupSelection)
            .Where(s => s >= 0)
            .DurableSubscribe(
                 errorDispatcher, 
                 s =>
                 {
                     
                     Category = KnowenCategorys[s ?? 0];
                 })
            .DisposeWith(Subscriptions);
    }
    
    public string? Name
    {
        get;
        [UsedImplicitly] set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Category
    {
        get;
        [UsedImplicitly] set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public int Amount
    {
        get;
        [UsedImplicitly] set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public int NeedAmount
    {
        get;
        [UsedImplicitly] set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReadOnlyObservableCollection<string> KnowenCategorys { get; }

    public int? PopupSelection
    {
        get;
        [UsedImplicitly] set => this.RaiseAndSetIfChanged(ref field, value);
    }
}