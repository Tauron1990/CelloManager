using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Feedback;

/// <summary>The input of one form. Every opening creates a new one.</summary>
public sealed partial class FeedbackFormViewModel : ViewModelBase
{
    // Stays the same, so that a repetition after a lost answer stores nothing twice.
    private readonly EntityId _id = EntityId.CreateNew();

    private readonly FeedbackContext _context;
    private readonly Func<FeedbackSubmission, Task<string?>> _submit;

    public FeedbackFormViewModel(
        ErrorDispatcher errorDispatcher,
        FeedbackContext context,
        TimeZoneInfo timeZone,
        Func<FeedbackSubmission, Task<string?>> submit)
        : base(errorDispatcher)
    {
        _context = context;
        _submit = submit;
        Details = FeedbackDetailsModel.Create(context, DateTimeOffset.UtcNow, timeZone, "beim Abschicken");

        // Nothing entered yet is not an error.
        _textErrorHelper = this.WhenAnyValue(m => m.Text, text => text is null ? null : FeedbackRules.CheckText(text))
                               .ToProperty(this, t => t.TextError)
                               .DisposeWith(CompositeDisposable);
        _nameErrorHelper = this.WhenAnyValue(m => m.Name, FeedbackRules.CheckName)
                               .ToProperty(this, t => t.NameError)
                               .DisposeWith(CompositeDisposable);
        _ = SubmitCommand.DisposeWith(CompositeDisposable);
    }

    public FeedbackDetailsModel Details { get; }

    [Reactive]
    public partial FeedbackKind Kind { get; set; }

    [Reactive]
    public partial string? Text { get; set; }

    [Reactive]
    public partial string? Name { get; set; }

    [Reactive]
    public partial bool IsSending { get; private set; }

    /// <summary>The reason why the server rejected the input.</summary>
    [Reactive]
    public partial string? Rejection { get; private set; }

    [ObservableAsProperty]
    public partial string? TextError { get; }

    [ObservableAsProperty]
    public partial string? NameError { get; }

    public string TextLabel => Kind == FeedbackKind.Wish ? "Was wünschst du dir?" : "Was ist passiert?";

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanSubmit))]
    private async Task Submit()
    {
        // A second click can arrive before the button is disabled.
        if(IsSending || Text is not { } text)
        {
            return;
        }

        IsSending = true;
        Rejection = null;
        try
        {
            Rejection = await _submit(new FeedbackSubmission(_id, Kind, text, string.IsNullOrWhiteSpace(Name) ? null : Name, _context)).ConfigureAwait(true);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
        finally
        {
            IsSending = false;
        }
    }

    // Uses the input itself, because the errors are updated by separate subscriptions.
    private IObservable<bool> CanSubmit()
        => this.WhenAnyValue(
            m => m.Text,
            m => m.Name,
            m => m.IsSending,
            (text, name, isSending) => !isSending && FeedbackRules.CheckText(text) is null && FeedbackRules.CheckName(name) is null);
}
