using System.Collections.Immutable;
using System.Globalization;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Databases;

/// <summary>The size of the databases and the button that compacts them.</summary>
public sealed partial class DatabaseCareViewModel : ViewModelBase
{
    private readonly IDatabaseCareManager _databaseCare;

    // Only the browser that started a compaction shows its result.
    private EntityId? _runId;

    public DatabaseCareViewModel(ErrorDispatcher errorDispatcher, IDatabaseCareManager databaseCare)
        : base(errorDispatcher)
    {
        _databaseCare = databaseCare;
        Status = new DatabaseCareStatus();
        _ = CompactCommand.DisposeWith(CompositeDisposable);
        databaseCare.Status.ObserveOnUserInterface().Subscribe(Receive).DisposeWith(CompositeDisposable);
    }

    /// <summary>The state of the server. All texts below are derived from it.</summary>
    [Reactive]
    public partial DatabaseCareStatus Status { get; private set; }

    /// <summary>False until the server has answered the request to measure.</summary>
    [Reactive]
    public partial bool IsMeasured { get; private set; }

    /// <summary>The reason why the server did not start the compaction.</summary>
    [Reactive]
    public partial string? Rejection { get; private set; }

    public bool IsMeasuring => !IsMeasured && Status is { IsUnreadable: false, IsCompacting: false };

    public string? UnreadableText => Status.IsUnreadable ? "Die Größe der Datenbanken lässt sich gerade nicht ermitteln." : null;

    public string? SizeText => Status.Usage is { } usage ? $"Größe aller Datenbanken: {DataSize.Format(usage.Size)}" : null;

    public string? FreeText => Status.Usage switch
    {
        null => null,
        { Free: 0 } => "Davon leer: nichts. Das Verkleinern lohnt sich gerade nicht.",
        { } usage => $"Davon leer: etwa {DataSize.Format(usage.Free)} ({(100.0 * usage.Free / usage.Size).ToString("F0", CultureInfo.CurrentCulture)} %)",
    };

    public string? SuccessText => OwnResult switch
    {
        { Gain: > 0 } result => $"Die Datenbanken sind jetzt {DataSize.Format(result.Gain)} kleiner.",
        { Failures.IsEmpty: true } => "Die Datenbanken waren schon so klein wie möglich.",
        _ => null,
    };

    public ImmutableList<string> FailureTexts
        => OwnResult is { } result ? [.. result.Failures.Select(failure => $"{failure.Database} wurde nicht verkleinert. {failure.Reason}")] : [];

    private CompactionResult? OwnResult => Status is { IsCompacting: false, LastCompaction: { } result } && result.RunId == _runId ? result : null;

    /// <summary>Called whenever the options are opened.</summary>
    public Task Open()
    {
        // A result that was already shown would only be confusing; that of a running compaction is still expected.
        if(OwnResult is not null) _runId = null;

        Rejection = null;
        return Measure();
    }

    private async Task Measure()
    {
        IsMeasured = false;
        try
        {
            await _databaseCare.Measure().ConfigureAwait(true);
            IsMeasured = true;
        }
        catch (Exception error)
        {
            Status = Status with { Usage = null, IsUnreadable = true };
            ErrorDispatcher.Send(error);
        }
    }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanCompact))]
    private async Task Compact()
    {
        EntityId? previous = _runId;
        Rejection = null;

        // Before the request, because the result can arrive before its response or although the response is lost.
        _runId = EntityId.CreateNew();
        try
        {
            if(await _databaseCare.Compact(_runId.Value).ConfigureAwait(true) is not { } error) return;

            _runId = previous;
            Rejection = error.Message;
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private IObservable<bool> CanCompact()
        => this.WhenAnyValue(
            m => m.Status,
            m => m.IsMeasured,
            (status, isMeasured) => isMeasured && status is { IsCompacting: false, Usage: not null });

    private void Receive(DatabaseCareStatus status)
    {
        // After an answered or failed request only a restarted server has no values. It measures only on request.
        bool isRestarted = (IsMeasured || Status.IsUnreadable) && status is { Usage: null, IsUnreadable: false, IsCompacting: false };

        // The reason for the rejection no longer applies.
        if(Status.IsCompacting && !status.IsCompacting) Rejection = null;

        // After an interruption the server sends its state again, without a new request to measure.
        if(Status.IsUnreadable) IsMeasured = true;

        Status = status;
        if(isRestarted) _ = Measure();
    }
}
