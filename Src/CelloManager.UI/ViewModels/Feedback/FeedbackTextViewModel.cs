using System.Collections.Immutable;
using ColloManager.Services;
using ColloManager.Services.Logic.Feedback;
using Flare.Abstractions;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Feedback;

/// <summary>The large text for a photo. Changes of it are not stored.</summary>
public sealed partial class FeedbackTextViewModel : ViewModelBase
{
    private readonly IBrowserFeatures _browser;
    private readonly ISnackbarService _snackbarService;

    public FeedbackTextViewModel(
        ErrorDispatcher errorDispatcher,
        IBrowserFeatures browser,
        ISnackbarService snackbarService,
        FeedbackEntry entry,
        TimeZoneInfo timeZone,
        bool canCopy)
        : base(errorDispatcher)
    {
        _browser = browser;
        _snackbarService = snackbarService;
        CanCopy = canCopy;
        Text = CreateText(entry, timeZone);
        _ = CopyCommand.DisposeWith(CompositeDisposable);
        _ = SwitchEditingCommand.DisposeWith(CompositeDisposable);
    }

    public bool CanCopy { get; }

    [Reactive]
    public partial string Text { get; set; }

    [Reactive]
    public partial bool IsEditing { get; private set; }

    [ReactiveCommand]
    private void SwitchEditing() => IsEditing = !IsEditing;

    [ReactiveCommand]
    private async Task Copy()
    {
        if(await _browser.Copy(Text).ConfigureAwait(true))
        {
            _snackbarService.Show("Der Text wurde kopiert.", SnackbarSeverity.Success);
            return;
        }

        _snackbarService.Show("Der Browser hat das Kopieren nicht erlaubt. Der Text lässt sich markieren.", SnackbarSeverity.Warning);
    }

    private static string CreateText(FeedbackEntry entry, TimeZoneInfo timeZone)
    {
        string kind = entry.Kind == FeedbackKind.Wish ? "WUNSCH" : "FEHLER";
        var header = $"{kind} · Version {entry.Context.Version} · Seite {entry.Context.PageTitle}";
        ImmutableList<string> messages = FeedbackTexts.FormatMessages(entry.Context, entry.Time, timeZone);
        string end = messages.IsEmpty ? string.Empty : $"\n\nLetzte Meldungen:\n{string.Join('\n', messages)}";
        return $"{header}\n\n{entry.Text}{end}";
    }
}
