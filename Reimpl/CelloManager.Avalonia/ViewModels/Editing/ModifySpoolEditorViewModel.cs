using System;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;

namespace CelloManager.ViewModels.Editing;

public partial class ModifySpoolEditorViewModel : SpoolEditorViewModelBase
{
    private readonly ReadySpoolModel _model;
    private readonly SpoolManager _manager;

    private ModifySpoolEditorViewModel(ReadySpoolModel model, SpoolManager manager, ErrorDispatcher errorDispatcher)
        : base(manager, errorDispatcher)
    {
        _model = model;
        _manager = manager;
        Name = model.Name;
        Category = model.Category;
        Amount = model.Amount;
        NeedAmount = model.NeedAmount;
    }

    private IObservable<bool> CanSave()
        => _manager.ValidateModifyName(
                        this.WhenAnyValue(m => m.Name, m => m.Category)
                            .Select(p => new OldValidateNameRequest(_model, p.Property1, p.Property2)))
                   .ObserveOn(RxSchedulers.MainThreadScheduler);

    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private void Save() => _manager.UpdateSpool(_model, Name, Category, Amount, NeedAmount);

    private IObservable<bool> CanDelete()
        => _manager.CanDelete(_model)
                  .ObserveOn(RxSchedulers.MainThreadScheduler);
    
    [ReactiveCommand(CanExecute = nameof(CanDelete))]
    private void Delete() => _manager.Delete(_model);

    public static ViewModelBase Create(ReadySpoolModel model, SpoolManager manager, ErrorDispatcher errorDispatcher)
        => new ModifySpoolEditorViewModel(model, manager, errorDispatcher);
}