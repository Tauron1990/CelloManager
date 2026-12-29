using System.Reactive.Linq;
using System.Reactive.Subjects;
using ReactiveUI;
using ReactiveUI.Reactive;

namespace CelloManager.UI.Components;

public sealed partial class CommandHelperViewModel<TParam, TResult> : ReactiveObject, IDisposable
{
    private readonly BehaviorSubject<IReactiveCommand<TParam, TResult>?> _commandSubject = new(value: null);

    public CommandHelperViewModel()
    {
        _isDisabledHelper =
            Observable.Switch(_commandSubject
                             .WhereNotNull()
                             .Select(c => c.CanExecute.Select(ce => !ce)))
                      .StartWith(false)
                      .ToProperty(this, ch => ch.IsDisabled);
        
    }
    
    public Action<IReactiveCommand<TParam, TResult>?> SetCommand => _commandSubject.OnNext;
    
    [ObservableAsProperty]
    public partial bool IsDisabled { get; }

    public async Task Execute(TParam param)
    {
        IObservable<IObservable<TResult>> executor =
            from command in _commandSubject.Take(1)
            where command is not null
            select command.Execute(param);
        await Observable.Switch(executor);
    }

    public void Dispose()
    {
        _commandSubject.Dispose();
        _isDisabledHelper?.Dispose();
    }
}