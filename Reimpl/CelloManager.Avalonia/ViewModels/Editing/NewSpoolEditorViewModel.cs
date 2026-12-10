using System;
using System.Reactive.Linq;
using CelloManager.Core.Logic;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;

namespace CelloManager.ViewModels.Editing;

public sealed partial class NewSpoolEditorViewModel(SpoolManager manager) : SpoolEditorViewModelBase(manager)
{
    private readonly SpoolManager _manager = manager;

    private IObservable<bool> CanSave()
        => _manager
          .ValidateName(
               this.WhenAnyValue(m => m.Name, m => m.Category)
                   .Select(t => new ValidateNameRequest(t.Property1, t.Property2)))
          .ObserveOn(RxSchedulers.MainThreadScheduler);
    
    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private void Save() => _manager.CreateSpool(Name, Category, Amount, NeedAmount);
}