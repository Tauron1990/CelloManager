using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>The types of finishing that can be selected for the parts of a job. Every browser can change them.</summary>
public sealed partial class JobFinishingViewModel : ViewModelBase
{
    private readonly IJobManager _jobManager;

    // The list on which the input is based; a difference means unsaved input.
    private FinishingList? _loaded;

    public JobFinishingViewModel(ErrorDispatcher errorDispatcher, IJobManager jobManager)
        : base(errorDispatcher)
    {
        _jobManager = jobManager;

        ChangedInput().Subscribe(CheckInput).DisposeWith(CompositeDisposable);
        DisposeCommands();
        jobManager.Finishing.ObserveOnUserInterface().Subscribe(Receive).DisposeWith(CompositeDisposable);
    }

    [Reactive]
    public partial ImmutableList<JobFinishingEntryViewModel> Entries { get; private set; } = [];

    /// <summary>False until the server has sent the list; saving before would overwrite it.</summary>
    [Reactive]
    public partial bool IsLoaded { get; private set; }

    [Reactive]
    public partial string? Message { get; private set; }

    /// <summary>The reason why the server rejected the input.</summary>
    [Reactive]
    public partial string? Rejection { get; private set; }

    public bool IsFirst(JobFinishingEntryViewModel entry) => Entries.IndexOf(entry) == 0;

    public bool IsLast(JobFinishingEntryViewModel entry) => Entries.IndexOf(entry) == Entries.Count - 1;

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if(disposing)
        {
            DisposeRows(Entries);
        }
    }

    [ReactiveCommand(CanExecute = nameof(CanAdd))]
    private void Add() => Entries = Entries.Add(CreateRow(string.Empty));

    [ReactiveCommand]
    private void Remove(JobFinishingEntryViewModel entry)
    {
        if(!Entries.Contains(entry))
        {
            return;
        }

        Entries = Entries.Remove(entry);
        entry.Dispose();
    }

    [ReactiveCommand]
    private void MoveUp(JobFinishingEntryViewModel entry) => Move(entry, -1);

    [ReactiveCommand]
    private void MoveDown(JobFinishingEntryViewModel entry) => Move(entry, 1);

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        Rejection = null;
        FinishingList list = ReadInput().Normalize();
        // The rows stay, so that the focus is not lost.
        for (var index = 0; index < Entries.Count; index++)
        {
            Entries[index].Text = list.Entries[index];
        }

        try
        {
            ErrorMessage? rejection = await _jobManager.SaveFinishing(list).ConfigureAwait(true);
            if(rejection is not null)
            {
                Rejection = rejection.Message;
                return;
            }

            _loaded = list;
            Message = "Die Weiterverarbeitung wurde gespeichert.";
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private void Move(JobFinishingEntryViewModel entry, int offset)
    {
        int index = Entries.IndexOf(entry);
        int target = index + offset;
        if(index < 0 || target < 0 || target >= Entries.Count)
        {
            return;
        }

        Entries = Entries.RemoveAt(index).Insert(target, entry);
    }

    private IObservable<bool> CanAdd()
        => this.WhenAnyValue(m => m.IsLoaded, m => m.Entries, (isLoaded, entries) => isLoaded && entries.Count < FinishingList.MaxEntries);

    private IObservable<bool> CanSave()
        => this.WhenAnyValue(m => m.IsLoaded)
               .CombineLatest(ChangedInput(), (isLoaded, input) => isLoaded && input.Normalize().FindProblem() is null);

    // Sends the input whenever rows or texts change.
    private IObservable<FinishingList> ChangedInput()
        => Observable.Switch(this.WhenAnyValue(m => m.Entries)
                                 .Select(entries => entries.Select(entry => entry.WhenAnyValue(e => e.Text).Select(_ => Unit.Default))
                                                           .Merge()
                                                           .StartWith(Unit.Default)))
                     .Select(_ => ReadInput());

    // The texts as they stand in the fields, so that an added empty row counts as unsaved input.
    private FinishingList ReadInput() => new(Entries.ConvertAll(entry => entry.Text ?? string.Empty));

    private void CheckInput(FinishingList input)
    {
        Message = null;
        ILookup<string, string> texts = input.Entries.Select(text => text.Trim()).ToLookup(text => text, StringComparer.OrdinalIgnoreCase);
        foreach (JobFinishingEntryViewModel entry in Entries)
        {
            string text = entry.Text?.Trim() ?? string.Empty;
            entry.IsDuplicate = text.Length > 0 && texts[text].Skip(1).Any();
        }
    }

    // Another browser may save at any time, which must not discard what is being typed here.
    private void Receive(FinishingList list)
    {
        if(_loaded is not null && ReadInput() != _loaded || list == _loaded)
        {
            return;
        }

        _loaded = list;
        ImmutableList<JobFinishingEntryViewModel> previous = Entries;
        Entries = list.Entries.ConvertAll(CreateRow);
        DisposeRows(previous);
        IsLoaded = true;
    }

    private JobFinishingEntryViewModel CreateRow(string text) => new(text, ErrorDispatcher);

    private static void DisposeRows(ImmutableList<JobFinishingEntryViewModel> rows)
    {
        foreach (JobFinishingEntryViewModel row in rows)
        {
            row.Dispose();
        }
    }

    private void DisposeCommands()
    {
        _ = AddCommand.DisposeWith(CompositeDisposable);
        _ = RemoveCommand.DisposeWith(CompositeDisposable);
        _ = MoveUpCommand.DisposeWith(CompositeDisposable);
        _ = MoveDownCommand.DisposeWith(CompositeDisposable);
        _ = SaveCommand.DisposeWith(CompositeDisposable);
    }
}
