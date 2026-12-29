using System.ComponentModel;
using System.Reactive.Linq;
using Excubo.Generators.Blazor;
using Microsoft.AspNetCore.Components;
using ReactiveUI;
using ReactiveUI.Primitives.ObservableEvents;
using ReactiveUI.Reactive;

namespace CelloManager.UI.Components;

[GenerateSetParametersAsync]
public partial class CommandHelper<TPram, TResult>
{
    private readonly IDisposable _subscription;
    
    public CommandHelper()
    {
        _subscription = this.WhenActivated(ViewActivated);
        
        ViewModel = new CommandHelperViewModel<TPram, TResult>();
        return;

        IEnumerable<IDisposable> ViewActivated()
        {
            IObservable<PropertyChangedEventArgs> propertyChanged = this.Events().PropertyChanged;
            IObservable<CommandHelperViewModel<TPram, TResult>> viewModel = 
                from property in propertyChanged 
                where property.PropertyName is nameof(ViewModel) && ViewModel is not null 
                select ViewModel;
            IObservable<IReactiveCommand<TPram, TResult>> command = 
                from property in propertyChanged 
                where property.PropertyName is nameof(Command) && Command is not null 
                select Command;

            yield return viewModel.StartWith(ViewModel)
                                  .CombineLatest(command.StartWith(Command))
                                  .Where(p => p.First is not null && p.Second is not null)
                                  .Subscribe(d => d.First!.SetCommand(d.Second));
        }
    }

    [Parameter]
    public IReactiveCommand<TPram, TResult>? Command
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    }

    [Parameter]
    public RenderFragment<(bool IsDisabled, Func<Task> OnExecute)>? ChildContent { get; set; }

    [Parameter] 
    public TPram CommandParameter { get; set; } = default!;

    private Task ExecuteCommand() => ViewModel?.Execute(CommandParameter) ?? Task.CompletedTask;

    protected override void Dispose(bool disposing)
    {
        _subscription.Dispose();
        ViewModel?.Dispose();
        base.Dispose(disposing);
    }
}