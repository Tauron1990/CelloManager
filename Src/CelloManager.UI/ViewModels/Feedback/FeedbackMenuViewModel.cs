using System.Reactive.Disposables;
using System.Reactive.Linq;
using CelloManager.UI.Layout;
using CelloManager.UI.ViewModels.Logging;
using ColloManager.Services;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Logging;
using DynamicData;
using Flare.Abstractions;
using Microsoft.AspNetCore.Components;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Feedback;

/// <summary>The entries of the menu and the form that they open on every page.</summary>
public sealed partial class FeedbackMenuViewModel : ViewModelBase
{
    private static readonly string ClientVersion = typeof(FeedbackMenuViewModel).Assembly.GetName().Version!.ToString(3);

    private readonly SerialDisposable _currentForm = new();
    private readonly IFeedbackManager _feedbackManager;
    private readonly MessagesViewModel _messages;
    private readonly LayoutData _layoutData;
    private readonly NavigationManager _navigation;
    private readonly IBrowserFeatures _browser;
    private readonly IBrowserTimeZone _timeZone;
    private readonly ISnackbarService _snackbarService;

    public FeedbackMenuViewModel(
        ErrorDispatcher errorDispatcher,
        IFeedbackManager feedbackManager,
        MessagesViewModel messages,
        LayoutData layoutData,
        NavigationManager navigation,
        IBrowserFeatures browser,
        IBrowserTimeZone timeZone,
        ISnackbarService snackbarService)
        : base(errorDispatcher)
    {
        _feedbackManager = feedbackManager;
        _messages = messages;
        _layoutData = layoutData;
        _navigation = navigation;
        _browser = browser;
        _timeZone = timeZone;
        _snackbarService = snackbarService;

        _ = _currentForm.DisposeWith(CompositeDisposable);
        _ = OpenFormCommand.DisposeWith(CompositeDisposable);
        _ = CloseFormCommand.DisposeWith(CompositeDisposable);
        _listLabelHelper = feedbackManager.Entries
                                          .ObserveOnUserInterface()
                                          .ToCollection()
                                          .Select(GetListLabel)
                                          .ToProperty(this, t => t.ListLabel, "Rückmeldungen")
                                          .DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial string ListLabel { get; }

    [Reactive]
    public partial FeedbackFormViewModel? Form { get; private set; }

    [Reactive]
    public partial bool IsFormOpen { get; set; }

    private static string GetListLabel(IReadOnlyCollection<FeedbackEntry> entries)
    {
        int count = entries.Count(entry => entry.State == FeedbackState.New);
        return count == 0 ? "Rückmeldungen" : $"Rückmeldungen ({count})";
    }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand]
    private async Task OpenForm()
    {
        try
        {
            FeedbackContext context = CreateContext(await _browser.GetUserAgent().ConfigureAwait(true));
            TimeZoneInfo timeZone = await _timeZone.Get().ConfigureAwait(true);
            FeedbackFormViewModel? form = null;
            form = new FeedbackFormViewModel(ErrorDispatcher, context, timeZone, submission => Submit(form, submission));
            Form = form;
            _currentForm.Disposable = form;
            IsFormOpen = true;
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    [ReactiveCommand]
    private void CloseForm() => IsFormOpen = false;

    private async Task<string?> Submit(FeedbackFormViewModel? form, FeedbackSubmission submission)
    {
        if(await _feedbackManager.Submit(submission).ConfigureAwait(true) is { } error)
        {
            return error.Message;
        }

        _snackbarService.Show("Danke! Die Rückmeldung ist eingegangen.", SnackbarSeverity.Success);

        // The answer may arrive after the form was opened again.
        if(ReferenceEquals(Form, form))
        {
            IsFormOpen = false;
        }

        return null;
    }

    private FeedbackContext CreateContext(string userAgent)
        => new(
            ClientVersion,
            FeedbackRules.Shorten(_layoutData.PageTitle, FeedbackRules.MaxDetailLength),
            FeedbackRules.Shorten($"/{_navigation.ToBaseRelativePath(_navigation.Uri)}", FeedbackRules.MaxAddressLength),
            BrowserName.Describe(userAgent),
            [.. _messages.Messages.Take(FeedbackRules.MaxMessages).Select(CreateMessage)]);

    private static FeedbackMessage CreateMessage(MessageModel message)
        => new(
            message.Time,
            string.Equals(message.Origin, MessageModel.ServerOrigin, StringComparison.Ordinal),
            message.IsWarning ? LogSeverity.Warning : LogSeverity.Error,
            FeedbackRules.Shorten($"{message.Source}: {message.Message}", FeedbackRules.MaxMessageLength));
}
