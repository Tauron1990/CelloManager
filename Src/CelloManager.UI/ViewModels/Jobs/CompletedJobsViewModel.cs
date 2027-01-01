using System.Collections.Immutable;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>The completed jobs, which are loaded page by page.</summary>
public sealed partial class CompletedJobsViewModel : ViewModelBase
{
    private readonly IJobManager _jobManager;
    private readonly IBrowserTimeZone _timeZone;

    // All requests run one after the other; whatever arrives in the meantime is only noted.
    private bool _isLoading;
    private int _wanted = JobRules.PageSize;
    private EntityId? _wantedVersion;
    private (EntityId? Version, int Count) _shown;

    public CompletedJobsViewModel(ErrorDispatcher errorDispatcher, IJobManager jobManager, IBrowserTimeZone timeZone)
        : base(errorDispatcher)
    {
        _jobManager = jobManager;
        _timeZone = timeZone;
        _ = ShowOlderCommand.DisposeWith(CompositeDisposable);
        _ = RetryCommand.DisposeWith(CompositeDisposable);
    }

    [Reactive]
    public partial ImmutableList<JobRowModel> Rows { get; private set; } = [];

    [Reactive]
    public partial bool HasOlder { get; private set; }

    [Reactive]
    public partial bool IsLoaded { get; private set; }

    [Reactive]
    public partial bool HasFailed { get; private set; }

    /// <summary>Starts a visit of the page with the first jobs; the result ends it.</summary>
    public IDisposable Open()
    {
        Rows = [];
        HasOlder = false;
        IsLoaded = false;
        HasFailed = false;
        _wanted = JobRules.PageSize;
        _wantedVersion = null;
        _shown = default;
        return _jobManager.Jobs.ObserveOnUserInterface().Subscribe(jobs => Refresh(jobs.CompletedVersion));
    }

    [ReactiveCommand(CanExecute = nameof(CanShowOlder))]
    private Task ShowOlder()
    {
        _wanted = _shown.Count + JobRules.PageSize;
        return Load();
    }

    [ReactiveCommand]
    private Task Retry() => Load();

    private IObservable<bool> CanShowOlder() => this.WhenAnyValue(m => m.HasOlder);

    private void Refresh(EntityId version)
    {
        _wantedVersion = version;
        _ = Load();
    }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task Load()
    {
        if(_isLoading)
        {
            return;
        }

        _isLoading = true;
        HasFailed = false;
        try
        {
            TimeZoneInfo timeZone = await _timeZone.Get().ConfigureAwait(true);
            while (_shown != (_wantedVersion, _wanted))
            {
                await LoadNext(timeZone).ConfigureAwait(true);
            }
        }
        catch (Exception error)
        {
            HasFailed = true;
            ErrorDispatcher.Send(error);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task LoadNext(TimeZoneInfo timeZone)
    {
        (EntityId? Version, int Count) wanted = (_wantedVersion, _wanted);
        CompletedJobs completed = await _jobManager.GetCompleted(wanted.Count).ConfigureAwait(true);
        if(wanted != (_wantedVersion, _wanted))
        {
            return;
        }

        Rows = JobRowModel.CreateCompleted(completed.Jobs, timeZone);
        HasOlder = completed.HasOlder;
        IsLoaded = true;
        _shown = wanted;
    }
}
