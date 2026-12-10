using System;
using System.Reactive.Disposables;
using System.Reactive.Subjects;

namespace CelloManager.ViewModels;

public sealed class SerialDisposableSubject<TData> : IObservable<TData>, IObserver<TData>, IDisposable
{
    private readonly BehaviorSubject<TData> _dataHolder;
    private readonly SerialDisposable _disposer = new();

    public SerialDisposableSubject(TData initial)
    {
        _disposer.Disposable = initial as IDisposable;
        _dataHolder = new BehaviorSubject<TData>(initial);
    }

    IDisposable IObservable<TData>.Subscribe(IObserver<TData> observer) => _dataHolder.Subscribe(observer);

    void IObserver<TData>.OnCompleted() => _dataHolder.OnCompleted();

    void IObserver<TData>.OnError(Exception error) => _dataHolder.OnError(error);

    public void OnNext(TData value)
    {
        _dataHolder.OnNext(value);
        _disposer.Disposable = value as IDisposable;
    }

    public void Dispose()
    {
        _dataHolder.Dispose();
        _disposer.Dispose();
    }
}