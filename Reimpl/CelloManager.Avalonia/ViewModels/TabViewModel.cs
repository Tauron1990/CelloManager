using System;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading.Tasks;
using DynamicData;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.ViewModels;

[Disposable]
#pragma warning disable MA0096
#pragma warning disable MA0097
public sealed partial class TabViewModel : ViewModelBase, IComparable<TabViewModel>
#pragma warning restore MA0097
#pragma warning restore MA0096
{
    private readonly Action _close;
    private readonly IObservable<bool> _canClose;

    [Dispose]
    private readonly CompositeDisposable _disposables = new();
    
    private TabViewModel(Action close, IObservable<string> titleProvider, IObservable<bool> canClose)
    {
        _close = close;
        _canClose = canClose;
        _canCloseHelper = canClose.ObserveOn(RxSchedulers.MainThreadScheduler).ToProperty(this, model => model.CanClose).DisposeWith(_disposables);
        _titleHelper = titleProvider.ObserveOn(RxSchedulers.MainThreadScheduler).ToProperty(this, model => model.Title).DisposeWith(_disposables);
    }

    [ObservableAsProperty]
    public partial bool CanClose { get; }

    [ObservableAsProperty]
    public partial string Title { get; }

    public ViewModelBase? Content
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    [ReactiveCommand(CanExecute = nameof(_canClose))]
    private void Close() => _close();

    public int CompareTo(TabViewModel? other) => string.Compare(Title, other?.Title, StringComparison.Ordinal);
    

    public static TabViewModel Create(ViewModelBase viewModelBase, ISourceList<ViewModelBase>? tabs)
    {
        IObservable<string> title = viewModelBase switch
        {
            ITabInfoProvider provider => provider.WhenAny(tp => tp.Title, change => change.Value),
            _ => Observable.Return("Unbekannt"),
        };

        IObservable<bool> canclose = viewModelBase switch
        {
            ITabInfoProvider provider when tabs is not null => provider.WhenAny(tp => tp.CanClose, change => change.Value),
            _ => Observable.Return(value: false),
        };

        #pragma warning disable MA0134
        return new TabViewModel(() => Task.Run(() => tabs?.Remove(viewModelBase)), title, canclose) { Content = viewModelBase };
        #pragma warning restore MA0134
    }
}