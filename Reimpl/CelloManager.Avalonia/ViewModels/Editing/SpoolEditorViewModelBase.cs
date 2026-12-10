using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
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

    public SpoolEditorViewModelBase(SpoolManager manager)
    {
        manager.KnowenCategorys
               .Transform(sc => sc.ToString())
               .ObserveOn(RxSchedulers.MainThreadScheduler)
               .Bind(out ReadOnlyObservableCollection<string> categorys)
               .Subscribe()
               .DisposeWith(Subscriptions);

        this.WhenAnyValue(m => m.Category)
            .Subscribe(nc =>
                       {
                           if (!string.IsNullOrWhiteSpace(nc) && KnowenCategorys?.Contains(nc) == true)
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
            .Subscribe(s => Category = KnowenCategorys?.ElementAt(s ?? 0))
            .DisposeWith(Subscriptions);


        KnowenCategorys = categorys;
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