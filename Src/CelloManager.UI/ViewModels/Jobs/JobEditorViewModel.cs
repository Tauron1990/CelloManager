using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Linq;
using CelloManager.UI.ViewModels.Foil;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>The content of one dialog for a new or changed job. Every opening of the dialog creates a new one.</summary>
public sealed partial class JobEditorViewModel : ViewModelBase
{
    private readonly EntityId _id;
    private readonly Func<JobEditorViewModel, Task> _save;

    // The version at the opening and those of all attempts to save, whose answers may have been lost.
    private ImmutableList<EntityId> _basedOn;

    public JobEditorViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager, IObservable<FinishingList> finishing, Job? job, Func<JobEditorViewModel, Task> save)
        : base(errorDispatcher)
    {
        _save = save;
        _id = job?.Id ?? EntityId.CreateNew();
        _basedOn = job is null ? [] : [job.Version];
        IsNew = job is null;
        TakeOver(job);

        JobFoils.Watch(spoolManager).Subscribe(foils => Foils = foils).DisposeWith(CompositeDisposable);
        ChangedParts()
           .CombineLatest(this.WhenAnyValue(m => m.Foils), (parts, foils) => (Parts: parts, Foils: foils))
           .Subscribe(state => state.Parts.ForEach(part => part.CheckFoil(state.Foils)))
           .DisposeWith(CompositeDisposable);
        WatchFinishing(finishing);
        ExplainInput();
        DisposeCommands();
    }

    public bool IsNew { get; }

    public string Title => IsNew ? "Neuer Auftrag" : "Auftrag bearbeiten";

    /// <summary>With only completed parts left, saving completes the job.</summary>
    public bool CompletesJob => Parts.TrueForAll(part => part.IsLocked);

    [Reactive]
    public partial string? Name { get; set; }

    [Reactive]
    public partial string? Customer { get; set; }

    /// <summary>The text of the date field.</summary>
    [Reactive]
    public partial string? DueDate { get; set; }

    [Reactive]
    public partial JobUrgency Urgency { get; set; }

    [Reactive]
    public partial ImmutableList<JobPartEditorViewModel> Parts { get; private set; } = [];

    /// <summary>Null until the foils are loaded.</summary>
    [Reactive]
    public partial IReadOnlyList<FoilOption>? Foils { get; private set; }

    /// <summary>The types that can be selected; null until they are loaded.</summary>
    [Reactive]
    public partial FinishingList? Finishing { get; private set; }

    /// <summary>Why nothing was saved.</summary>
    [Reactive]
    public partial string? Rejection { get; set; }

    [ObservableAsProperty]
    public partial string? NameError { get; }

    [ObservableAsProperty]
    public partial string? CustomerError { get; }

    /// <summary>Only for valid input. Every call is a new attempt to save.</summary>
    public SaveJobRequest CreateRequest()
    {
        EntityId version = EntityId.CreateNew();
        Job job = new(_id, version, Name ?? string.Empty, Customer, JobTexts.FromField(DueDate).GetValueOrDefault(), Urgency, Parts.ConvertAll(part => part.ToPart()));
        SaveJobRequest request = new(job.Normalize(), _basedOn);
        _basedOn = _basedOn.Add(version);
        return request;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if(!disposing)
        {
            return;
        }

        foreach (JobPartEditorViewModel part in Parts)
        {
            part.Dispose();
        }
    }

    [ReactiveCommand(CanExecute = nameof(CanAddPart))]
    private void AddPart() => SetParts(Parts.Add(new JobPartEditorViewModel(ErrorDispatcher, null)));

    [ReactiveCommand(CanExecute = nameof(CanRemovePart))]
    private void RemovePart(JobPartEditorViewModel part)
    {
        if(part.IsLocked || Parts.Count == 1)
        {
            return;
        }

        SetParts(Parts.Remove(part));
        part.Dispose();
    }

    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private Task Save() => _save(this);

    private void TakeOver(Job? job)
    {
        Name = job?.Name;
        Customer = job?.Customer;
        DueDate = job is null ? null : JobTexts.ToField(job.DueDate);
        Urgency = job?.Urgency ?? JobUrgency.Normal;
        SetParts(job is null
                     ? [new JobPartEditorViewModel(ErrorDispatcher, null)]
                     : job.Parts.ConvertAll(part => new JobPartEditorViewModel(ErrorDispatcher, part)));
    }

    private void SetParts(ImmutableList<JobPartEditorViewModel> parts)
    {
        for (var index = 0; index < parts.Count; index++)
        {
            parts[index].Title = JobRowModel.GetDefaultName(index);
        }

        Parts = parts;
    }

    private IObservable<bool> CanAddPart() => this.WhenAnyValue(m => m.Parts, parts => parts.Count < JobRules.MaxParts);

    private IObservable<bool> CanRemovePart() => this.WhenAnyValue(m => m.Parts, parts => parts.Count > 1);

    // Uses the input itself, because the errors are updated by separate subscriptions.
    private IObservable<bool> CanSave()
        => this.WhenAnyValue(m => m.Name, m => m.Customer, m => m.DueDate, IsValid)
               .CombineLatest(ChangedParts(), (isValid, parts) => isValid && parts.TrueForAll(part => part.IsValid));

    private static bool IsValid(string? name, string? customer, string? dueDate)
        => JobRules.CheckName(name) is null && JobRules.CheckCustomer(customer) is null && JobTexts.FromField(dueDate) is not null;

    // Sends the parts whenever they or their input change.
    private IObservable<ImmutableList<JobPartEditorViewModel>> ChangedParts()
        => Observable.Switch(this.WhenAnyValue(m => m.Parts).Select(parts => parts.Select(part => part.Changes).Merge().Select(_ => parts)));

    private void WatchFinishing(IObservable<FinishingList> finishing)
    {
        finishing.ObserveOnUserInterface().Subscribe(list => Finishing = list).DisposeWith(CompositeDisposable);
        ChangedParts()
           .CombineLatest(this.WhenAnyValue(m => m.Finishing), (parts, list) => (Parts: parts, List: list))
           .Subscribe(state => state.Parts.ForEach(part => part.CheckFinishing(state.List)))
           .DisposeWith(CompositeDisposable);
    }

    private void ExplainInput()
    {
        _nameErrorHelper = this.WhenAnyValue(m => m.Name)
                               .Select(name => string.IsNullOrWhiteSpace(name) ? null : JobRules.CheckName(name))
                               .ToProperty(this, t => t.NameError)
                               .DisposeWith(CompositeDisposable);
        _customerErrorHelper = this.WhenAnyValue(m => m.Customer)
                                   .Select(JobRules.CheckCustomer)
                                   .ToProperty(this, t => t.CustomerError)
                                   .DisposeWith(CompositeDisposable);
    }

    private void DisposeCommands()
    {
        _ = AddPartCommand.DisposeWith(CompositeDisposable);
        _ = RemovePartCommand.DisposeWith(CompositeDisposable);
        _ = SaveCommand.DisposeWith(CompositeDisposable);
    }
}
