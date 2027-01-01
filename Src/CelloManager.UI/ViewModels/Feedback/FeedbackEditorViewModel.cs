using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Feedback;

/// <summary>State and answer of one feedback. Every opening of the dialog creates a new one.</summary>
public sealed partial class FeedbackEditorViewModel : ViewModelBase
{
    private readonly IFeedbackManager _feedbackManager;
    private readonly EntityId _id;
    private readonly Action _saved;

    public FeedbackEditorViewModel(ErrorDispatcher errorDispatcher, IFeedbackManager feedbackManager, FeedbackEntry entry, Action saved)
        : base(errorDispatcher)
    {
        _feedbackManager = feedbackManager;
        _id = entry.Id;
        _saved = saved;
        Text = entry.Text;
        State = entry.State;
        Answer = entry.Answer;

        _answerErrorHelper = this.WhenAnyValue(m => m.Answer, FeedbackRules.CheckAnswer)
                                 .ToProperty(this, t => t.AnswerError)
                                 .DisposeWith(CompositeDisposable);
        _ = SaveCommand.DisposeWith(CompositeDisposable);
    }

    public static IReadOnlyList<FeedbackState> States { get; } = Enum.GetValues<FeedbackState>();

    public string Text { get; }

    [Reactive]
    public partial FeedbackState State { get; set; }

    [Reactive]
    public partial string? Answer { get; set; }

    /// <summary>Why nothing was saved.</summary>
    [Reactive]
    public partial string? Message { get; private set; }

    [ObservableAsProperty]
    public partial string? AnswerError { get; }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        Message = null;
        try
        {
            FeedbackResult result = await _feedbackManager.Update(_id, State, Answer).ConfigureAwait(true);
            if(result.Outcome == FeedbackOutcome.Done)
            {
                _saved();
                return;
            }

            Message = result.Outcome switch
            {
                FeedbackOutcome.NotFound => FeedbackTexts.MissingMessage,
                FeedbackOutcome.Invalid => result.Reason,
                _ => FeedbackTexts.ForbiddenMessage,
            };
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    // Uses the input itself, because the error is updated by a separate subscription.
    private IObservable<bool> CanSave() => this.WhenAnyValue(m => m.Answer, answer => FeedbackRules.CheckAnswer(answer) is null);
}
