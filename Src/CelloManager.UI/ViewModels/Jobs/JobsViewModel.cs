using System.Collections.Immutable;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Jobs;
using Flare.Abstractions;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>The page of the jobs.</summary>
public sealed partial class JobsViewModel : ViewModelBase
{
    private readonly SerialDisposable _currentEditor = new();
    private readonly IJobManager _jobManager;
    private readonly ISpoolManager _spoolManager;
    private readonly ISpoolPriceManager _spoolPriceManager;
    private readonly IBrowserTimeZone _timeZone;
    private readonly TimeProvider _timeProvider;
    private readonly ISnackbarService _snackbarService;
    private Job? _pendingDelete;

    public JobsViewModel(
        ErrorDispatcher errorDispatcher,
        IJobManager jobManager,
        ISpoolManager spoolManager,
        ISpoolPriceManager spoolPriceManager,
        CompletedJobsViewModel completed,
        IBrowserTimeZone timeZone,
        TimeProvider timeProvider,
        ISnackbarService snackbarService)
        : base(errorDispatcher)
    {
        _jobManager = jobManager;
        _spoolManager = spoolManager;
        _spoolPriceManager = spoolPriceManager;
        _timeZone = timeZone;
        _timeProvider = timeProvider;
        _snackbarService = snackbarService;
        Completed = completed;

        _ = _currentEditor.DisposeWith(CompositeDisposable);
        DisposeCommands();
    }

    public CompletedJobsViewModel Completed { get; }

    [Reactive]
    public partial ImmutableList<JobRowModel> Rows { get; private set; } = [];

    [Reactive]
    public partial bool IsLoaded { get; private set; }

    [Reactive]
    public partial JobEditorViewModel? Editor { get; private set; }

    [Reactive]
    public partial bool IsEditorOpen { get; set; }

    [Reactive]
    public partial string? DeleteQuestion { get; private set; }

    [Reactive]
    public partial bool IsDeleteDialogOpen { get; set; }

    /// <summary>Starts a visit of the page; the result ends it.</summary>
    public IDisposable Open()
    {
        Close();
        Rows = [];
        IsLoaded = false;
        return new CompositeDisposable(Completed.Open(), WatchRows(), Disposable.Create(Close));
    }

    private IDisposable WatchRows()
        => _jobManager.Jobs.ObserveOnUserInterface()
                      .CombineLatest(
                           WatchFoilIds(),
                           Observable.FromAsync(_timeZone.Get),
                           JobConsumptionBasis.Watch(_jobManager, _spoolPriceManager),
                           (jobs, foils, timeZone, consumption) => (Jobs: jobs, Foils: foils, TimeZone: timeZone, Consumption: consumption))
                      .ObserveOnUserInterface()
                      .Subscribe(state => Receive(state.Jobs, state.Foils, state.TimeZone, state.Consumption));

    // Without foils, nothing is marked as missing.
    private IObservable<IReadOnlySet<EntityId>?> WatchFoilIds()
        => JobFoils.Watch(_spoolManager)
                   .Select(foils => (IReadOnlySet<EntityId>?)foils.Select(foil => SpoolData.CreateId(foil.Name, foil.Category)).ToHashSet())
                   .StartWith((IReadOnlySet<EntityId>?)null);

    private void Receive(JobList jobs, IReadOnlySet<EntityId>? foils, TimeZoneInfo timeZone, JobConsumptionBasis? consumption)
    {
        DateOnly today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), timeZone).DateTime);
        Rows = JobRowModel.CreateOpen(jobs.Open, foils, today, consumption);
        IsLoaded = true;
    }

    private void Close()
    {
        IsEditorOpen = false;
        IsDeleteDialogOpen = false;
        Editor = null;
        _currentEditor.Disposable = Disposable.Empty;
        DeleteQuestion = null;
        _pendingDelete = null;
    }

    [ReactiveCommand]
    private void Create() => OpenEditor(null);

    [ReactiveCommand]
    private void Edit(JobRowModel row) => OpenEditor(row.Job);

    [ReactiveCommand]
    private void CancelEdit() => IsEditorOpen = false;

    [ReactiveCommand]
    private Task Complete(JobRowModel row) => Change(() => _jobManager.CompletePart(row.Job.Id, row.Part.Id));

    [ReactiveCommand]
    private Task Reopen(JobRowModel row) => Change(() => _jobManager.ReopenPart(row.Job.Id, row.Part.Id));

    [ReactiveCommand]
    private void Delete(JobRowModel row)
    {
        _pendingDelete = row.Job;
        int count = row.Job.Parts.Count;
        string parts = count == 1 ? "1 Teil" : $"{count} Teilen";
        DeleteQuestion = $"„{row.Job.Name}“ mit {parts} wird endgültig gelöscht.";
        IsDeleteDialogOpen = true;
    }

    [ReactiveCommand]
    private void CancelDelete() => IsDeleteDialogOpen = false;

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand]
    private async Task ConfirmDelete()
    {
        IsDeleteDialogOpen = false;
        if(_pendingDelete is not { } job)
        {
            return;
        }

        try
        {
            // A job that another browser has already deleted needs no message.
            await _jobManager.Delete(job.Id).ConfigureAwait(true);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private void OpenEditor(Job? job)
    {
        JobEditorViewModel editor = new(ErrorDispatcher, _spoolManager, _jobManager.Finishing, job, Save);
        Editor = editor;
        _currentEditor.Disposable = editor;
        IsEditorOpen = true;
    }

    private async Task Save(JobEditorViewModel editor)
    {
        editor.Rejection = null;
        try
        {
            SaveJobRequest request = editor.CreateRequest();
            JobResult result = await (editor.IsNew ? _jobManager.Create(request) : _jobManager.Update(request)).ConfigureAwait(true);
            if(result.Outcome != JobOutcome.Done)
            {
                editor.Rejection = JobTexts.GetRejection(result);
                return;
            }

            Announce(result);

            // The answer may arrive after another dialog was opened.
            if(ReferenceEquals(Editor, editor))
            {
                IsEditorOpen = false;
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    // The rows change only with the next list of the server.
    private async Task Change(Func<Task<JobResult>> change)
    {
        try
        {
            JobResult result = await change().ConfigureAwait(true);
            if(result.Outcome != JobOutcome.Done)
            {
                _snackbarService.Show(JobTexts.NotFoundMessage, SnackbarSeverity.Warning);
                return;
            }

            Announce(result);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private void Announce(JobResult result)
    {
        if(result.IsCompleted)
        {
            _snackbarService.Show(JobTexts.CompletedMessage, SnackbarSeverity.Success);
        }
    }

    private void DisposeCommands()
    {
        _ = CreateCommand.DisposeWith(CompositeDisposable);
        _ = EditCommand.DisposeWith(CompositeDisposable);
        _ = CancelEditCommand.DisposeWith(CompositeDisposable);
        _ = CompleteCommand.DisposeWith(CompositeDisposable);
        _ = ReopenCommand.DisposeWith(CompositeDisposable);
        _ = DeleteCommand.DisposeWith(CompositeDisposable);
        _ = CancelDeleteCommand.DisposeWith(CompositeDisposable);
        _ = ConfirmDeleteCommand.DisposeWith(CompositeDisposable);
    }
}
