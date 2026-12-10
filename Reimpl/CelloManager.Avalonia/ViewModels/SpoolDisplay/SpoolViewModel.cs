using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.DataOperators;
using CelloManager.Core.Logic;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;

namespace CelloManager.ViewModels.SpoolDisplay;

#pragma warning disable MA0096
#pragma warning disable MA0097
public sealed partial class SpoolViewModel : ViewModelBase, IUpdateAware<ReadySpoolModel>, IComparable<SpoolViewModel>
#pragma warning restore MA0097
#pragma warning restore MA0096
{
    private ReadySpoolModel _model;

    public SpoolViewModel(ReadySpoolModel model)
    {
        UpdateModel(model);
    }

    public ReadySpoolModel Model
    {
        get => _model;
        private set => this.RaiseAndSetIfChanged(ref _model, value);
    }

    [Reactive]
    public partial SpoolName LargeName { get; private set; }

    [Reactive]
    public partial string SmallName { get; private set; }

    [Reactive]
    public partial SpoolAmount Amount { get; private set; }

    [Reactive]
    public partial SpoolAmount NeedAmount { get; private set; }

    [Reactive]
    public partial bool NeedAmountSet { get; private set; }

    [ReactiveCommand(CanExecute = nameof(CanIncrement))]
    private IObservable<Unit> Increment() => Model.RunIncrement();

    private IObservable<bool> CanIncrement()
        => this.WhenAnyValue(m => m.Amount)
               .Select(amount => amount < 1000)
               .ObserveOn(RxSchedulers.MainThreadScheduler);
    
    [ReactiveCommand(CanExecute = nameof(CanDecrement))]
    private IObservable<Unit> Decrement() => Model.RunDecrement();

    private IObservable<bool> CanDecrement()
        => this.WhenAnyValue(m => m.Amount)
               .Select(amount => amount > 0)
               .ObserveOn(RxSchedulers.MainThreadScheduler);

    public void Update(ReadySpoolModel model) => UpdateModel(model);

    [MemberNotNull(nameof(LargeName))]
    [MemberNotNull(nameof(SmallName))]
    [MemberNotNull(nameof(Model))]
    [MemberNotNull(nameof(LargeName))]
    [MemberNotNull(nameof(SmallName))]
    [MemberNotNull(nameof(_model))]
    private void UpdateModel(ReadySpoolModel model)
    {
        Model = model;

        Model = model;
        Amount = model.Amount;
        NeedAmount = model.NeedAmount;
        NeedAmountSet = model.NeedAmountSet;

        ReadOnlySpan<char> str = model.Name.ToString().AsSpan();
        int largeCount = model.Name.ToString().Count(char.IsDigit) + model.Name.ToString().Count(c => c == ',');

        if (largeCount == 0)
        {
            LargeName = model.Name;
            SmallName = string.Empty;
        }
        else
        {
            LargeName = new string(str[..largeCount]);
            SmallName = new string(str[largeCount..]);
        }
        
        #pragma warning disable CS8774
    }
    #pragma warning restore CS8774
    int IComparable<SpoolViewModel>.CompareTo(SpoolViewModel? other) => ReadySpoolSorter.ModelSorter.Compare(Model, other?.Model);
}