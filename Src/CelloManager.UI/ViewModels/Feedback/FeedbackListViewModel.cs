using System.Collections.Immutable;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Flare.Abstractions;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Feedback;

/// <summary>The page with all feedback.</summary>
public sealed partial class FeedbackListViewModel : ViewModelBase
{
    private readonly SerialDisposable _currentEditor = new();
    private readonly SerialDisposable _currentTextView = new();
    private readonly IFeedbackManager _feedbackManager;
    private readonly IBrowserTimeZone _timeZoneSource;
    private readonly IBrowserFeatures _browser;
    private readonly ISnackbarService _snackbarService;
    private TimeZoneInfo _timeZone = TimeZoneInfo.Utc;
    private bool _canCopy;

    public FeedbackListViewModel(
        ErrorDispatcher errorDispatcher,
        IFeedbackManager feedbackManager,
        IBrowserTimeZone timeZone,
        IBrowserFeatures browser,
        ISnackbarService snackbarService)
        : base(errorDispatcher)
    {
        _feedbackManager = feedbackManager;
        _timeZoneSource = timeZone;
        _browser = browser;
        _snackbarService = snackbarService;

        _ = _currentEditor.DisposeWith(CompositeDisposable);
        _ = _currentTextView.DisposeWith(CompositeDisposable);
        DisposeCommands();
    }

    [Reactive]
    public partial ImmutableList<FeedbackModel> OpenEntries { get; private set; } = [];

    [Reactive]
    public partial ImmutableList<FeedbackModel> ClosedEntries { get; private set; } = [];

    /// <summary>False while it is unknown what this browser may do.</summary>
    [Reactive]
    public partial bool IsLoaded { get; private set; }

    [Reactive]
    public partial FeedbackAccess Access { get; private set; }

    [Reactive]
    public partial FeedbackEditorViewModel? Editor { get; private set; }

    [Reactive]
    public partial bool IsEditorOpen { get; set; }

    [Reactive]
    public partial FeedbackTextViewModel? TextView { get; private set; }

    [Reactive]
    public partial bool IsTextOpen { get; set; }

    [Reactive]
    public partial FeedbackModel? PendingDelete { get; private set; }

    [Reactive]
    public partial bool IsDeleteDialogOpen { get; set; }

    public bool CanChange => Access == FeedbackAccess.ServerPc;

    public string? Hint => FeedbackTexts.GetHint(Access);

    /// <summary>Starts a visit of the page; the result ends it.</summary>
    public IDisposable Open()
    {
        IsEditorOpen = false;
        IsTextOpen = false;
        IsDeleteDialogOpen = false;
        IsLoaded = false;
        Access = FeedbackAccess.ReadOnly;

        // An empty list is not sent, so what was deleted since the last visit would stay.
        OpenEntries = [];
        ClosedEntries = [];
        return Observable.FromAsync(Prepare)
                         .SelectMany(_ => _feedbackManager.Entries.ObserveOnUserInterface().ToCollection())
                         .Subscribe(Receive);
    }

    // Without an answer everything stays readable, but nothing can be changed.
    private async Task Prepare()
    {
        _timeZone = await _timeZoneSource.Get().ConfigureAwait(true);
        _canCopy = await _browser.CanCopy().ConfigureAwait(true);
        try
        {
            Access = await _feedbackManager.GetAccess().ConfigureAwait(true);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }

        IsLoaded = true;
    }

    private void Receive(IReadOnlyCollection<FeedbackEntry> entries)
    {
        ImmutableList<FeedbackModel> models = [.. entries.OrderByDescending(entry => entry.Time).Select(entry => FeedbackModel.Create(entry, _timeZone))];
        OpenEntries = [.. models.Where(model => model.Entry.IsOpen)];
        ClosedEntries = [.. models.Where(model => !model.Entry.IsOpen)];
    }

    [ReactiveCommand]
    private void Edit(FeedbackModel model)
    {
        FeedbackEditorViewModel? editor = null;
        editor = new FeedbackEditorViewModel(
            ErrorDispatcher,
            _feedbackManager,
            model.Entry,
            () =>
            {
                // The answer may arrive after another feedback was opened.
                if(ReferenceEquals(Editor, editor)) IsEditorOpen = false;
            });
        Editor = editor;
        _currentEditor.Disposable = editor;
        IsEditorOpen = true;
    }

    [ReactiveCommand]
    private void CancelEdit() => IsEditorOpen = false;

    [ReactiveCommand]
    private void ShowText(FeedbackModel model)
    {
        FeedbackTextViewModel textView = new(ErrorDispatcher, _browser, _snackbarService, model.Entry, _timeZone, _canCopy);
        TextView = textView;
        _currentTextView.Disposable = textView;
        IsTextOpen = true;
    }

    [ReactiveCommand]
    private void CloseText() => IsTextOpen = false;

    [ReactiveCommand]
    private void Delete(FeedbackModel model)
    {
        PendingDelete = model;
        IsDeleteDialogOpen = true;
    }

    [ReactiveCommand]
    private void CancelDelete() => IsDeleteDialogOpen = false;

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand]
    private async Task ConfirmDelete()
    {
        IsDeleteDialogOpen = false;
        if(PendingDelete is not { } model)
        {
            return;
        }

        try
        {
            FeedbackResult result = await _feedbackManager.Delete(model.Id).ConfigureAwait(true);
            if(result.Outcome == FeedbackOutcome.Forbidden)
            {
                ErrorDispatcher.Send(new ErrorMessage("Rückmeldung", FeedbackTexts.ForbiddenMessage));
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private void DisposeCommands()
    {
        _ = EditCommand.DisposeWith(CompositeDisposable);
        _ = CancelEditCommand.DisposeWith(CompositeDisposable);
        _ = ShowTextCommand.DisposeWith(CompositeDisposable);
        _ = CloseTextCommand.DisposeWith(CompositeDisposable);
        _ = DeleteCommand.DisposeWith(CompositeDisposable);
        _ = CancelDeleteCommand.DisposeWith(CompositeDisposable);
        _ = ConfirmDeleteCommand.DisposeWith(CompositeDisposable);
    }
}
