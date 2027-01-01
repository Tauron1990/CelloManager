using System.Reactive;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Mails;

/// <summary>The editor of one template. Other browsers cannot change its input.</summary>
public sealed partial class MailTemplateEditorViewModel : ViewModelBase
{
    private readonly Action _close;
    private readonly MailTemplate _original;
    private readonly IMailTemplateManager _templateManager;
    private readonly MailTemplate _template;

    public MailTemplateEditorViewModel(ErrorDispatcher errorDispatcher, IMailTemplateManager templateManager, MailTemplate template, Action close)
        : base(errorDispatcher)
    {
        _templateManager = templateManager;
        _template = template;
        _close = close;
        Name = template.Name;
        Recipient = template.Recipient;
        Subject = template.Subject;
        PositionLine = template.PositionLine;
        Text = template.Text;
        GeneralFields = new MailFieldListViewModel("Allgemeine Felder", template.Fields, MailTemplate.MaxFields, errorDispatcher);
        PositionFields = new MailFieldListViewModel("Felder je Position", template.PositionFields, MailTemplate.MaxPositionFields, errorDispatcher);
        _ = GeneralFields.DisposeWith(CompositeDisposable);
        _ = PositionFields.DisposeWith(CompositeDisposable);
        _original = ToTemplate();

        ChangedInput().Subscribe(_ => ReviewInput()).DisposeWith(CompositeDisposable);
        GeneralFields.FinishedInput().Merge(PositionFields.FinishedInput()).Subscribe(_ => RenamePlaceholders()).DisposeWith(CompositeDisposable);
        ExplainInput();
        DisposeCommands();
    }

    public MailFieldListViewModel GeneralFields { get; }

    public MailFieldListViewModel PositionFields { get; }

    [Reactive]
    public partial string? Name { get; set; }

    [Reactive]
    public partial string? Recipient { get; set; }

    [Reactive]
    public partial string? Subject { get; set; }

    [Reactive]
    public partial string? PositionLine { get; set; }

    [Reactive]
    public partial string? Text { get; set; }

    [ObservableAsProperty]
    public partial string? NameError { get; }

    [ObservableAsProperty]
    public partial string? RecipientError { get; }

    [ObservableAsProperty]
    public partial string? SubjectError { get; }

    [ObservableAsProperty]
    public partial string? PositionLineError { get; }

    [ObservableAsProperty]
    public partial string? TextError { get; }

    [Reactive]
    public partial bool HasPositions { get; private set; }

    /// <summary>The first reason why the input cannot be saved.</summary>
    [Reactive]
    public partial string? Problem { get; private set; }

    /// <summary>The reason why the server rejected the input.</summary>
    [Reactive]
    public partial string? Rejection { get; private set; }

    [Reactive]
    public partial MailPreview? PreviewedMail { get; private set; }

    [Reactive]
    public partial bool IsPreviewOpen { get; set; }

    [Reactive]
    public partial bool IsDiscardDialogOpen { get; set; }

    /// <summary>The explanation of the text whose help was opened last.</summary>
    [Reactive]
    public partial MailTextHelp? Help { get; private set; }

    [Reactive]
    public partial bool IsHelpOpen { get; set; }

    public IObservable<Unit> ChangedInput()
        => this.WhenAnyValue(m => m.Name, m => m.Recipient, m => m.Subject, m => m.PositionLine, m => m.Text, (_, _, _, _, _) => Unit.Default)
               .Merge(GeneralFields.ChangedInput())
               .Merge(PositionFields.ChangedInput());

    public MailTemplate ToTemplate()
        => _template with
        {
            Name = Name?.Trim() ?? string.Empty,
            Recipient = Recipient?.Trim() ?? string.Empty,
            Subject = Subject?.Trim() ?? string.Empty,
            Fields = GeneralFields.ToFields(),
            PositionFields = PositionFields.ToFields(),
            PositionLine = PositionFields.Fields.IsEmpty ? string.Empty : PositionLine ?? string.Empty,
            Text = Text ?? string.Empty,
        };

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanSend))]
    private async Task Save()
    {
        RenamePlaceholders();
        Rejection = null;
        try
        {
            if(await _templateManager.Save(ToTemplate()).ConfigureAwait(true) is { } error)
            {
                Rejection = error.Message;
                return;
            }

            _close();
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    [ReactiveCommand(CanExecute = nameof(CanSend))]
    private async Task Preview()
    {
        RenamePlaceholders();
        Rejection = null;
        try
        {
            switch (await _templateManager.Preview(ToTemplate()).ConfigureAwait(true))
            {
                case MailPreview preview:
                    PreviewedMail = preview;
                    IsPreviewOpen = true;
                    break;
                case ErrorMessage error:
                    Rejection = error.Message;
                    break;
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    [ReactiveCommand]
    private void Cancel()
    {
        if(ToTemplate().Equals(_original))
        {
            _close();
            return;
        }

        IsDiscardDialogOpen = true;
    }

    [ReactiveCommand]
    private void ConfirmDiscard()
    {
        IsDiscardDialogOpen = false;
        _close();
    }

    [ReactiveCommand]
    private void KeepEditing() => IsDiscardDialogOpen = false;

    [ReactiveCommand]
    private void ClosePreview() => IsPreviewOpen = false;

    [ReactiveCommand]
    private void ShowHelp(MailTextKind text)
    {
        Help = MailTextHelp.Create(text, ToTemplate());
        IsHelpOpen = true;
    }

    [ReactiveCommand]
    private void CloseHelp() => IsHelpOpen = false;

    private IObservable<bool> CanSend() => this.WhenAnyValue(m => m.Problem).Select(problem => problem is null);

    private void ReviewInput()
    {
        MailFieldViewModel[] fields = [.. GeneralFields.Fields, .. PositionFields.Fields];
        foreach (IGrouping<string, MailFieldViewModel> group in fields.GroupBy(field => field.Placeholder?.Trim() ?? string.Empty, StringComparer.Ordinal))
        {
            bool isDuplicate = group.Skip(1).Any();
            foreach (MailFieldViewModel field in group)
            {
                field.IsDuplicate = isDuplicate;
            }
        }

        HasPositions = !PositionFields.Fields.IsEmpty;
        MailTemplate template = ToTemplate();
        Problem = template.FindProblem();
        GeneralFields.Warning = MailRemovedFields.ExplainGeneral(template, GeneralFields.Removed);
        PositionFields.Warning = MailRemovedFields.ExplainPositions(template, PositionFields.Removed);
    }

    // The texts follow only finished placeholders, because an unfinished one can be the name of something else.
    private void RenamePlaceholders()
    {
        Dictionary<string, string> general = FinishPlaceholders(GeneralFields);
        Dictionary<string, string> positions = FinishPlaceholders(PositionFields);
        if(general.Count == 0 && positions.Count == 0)
        {
            return;
        }

        // A new field can have taken the former name of another one; then the general field wins.
        Dictionary<string, string> line = new(general, StringComparer.Ordinal);
        foreach ((string previous, string current) in positions)
        {
            _ = line.TryAdd(previous, current);
        }

        Dictionary<string, string> none = new(StringComparer.Ordinal);
        Subject = MailPlaceholderReferences.Rename(Subject ?? string.Empty, general, none);
        PositionLine = MailPlaceholderReferences.Rename(PositionLine ?? string.Empty, line, none);
        Text = MailPlaceholderReferences.Rename(Text ?? string.Empty, general, positions);
    }

    private static Dictionary<string, string> FinishPlaceholders(MailFieldListViewModel list)
    {
        Dictionary<string, string> renamed = new(StringComparer.Ordinal);
        foreach (MailFieldViewModel field in list.Fields)
        {
            // No text uses a new field yet.
            if(field.TryFinishPlaceholder(out string previous, out string current) && previous.Length > 0)
            {
                renamed[previous] = current;
            }
        }

        return renamed;
    }

    private void ExplainInput()
    {
        _nameErrorHelper = this.WhenAnyValue(m => m.Name)
                               .Select(name => MailRules.CheckName(name?.Trim()))
                               .ToProperty(this, t => t.NameError)
                               .DisposeWith(CompositeDisposable);
        _recipientErrorHelper = this.WhenAnyValue(m => m.Recipient)
                                    .Select(recipient => MailRules.CheckRecipient(recipient?.Trim()))
                                    .ToProperty(this, t => t.RecipientError)
                                    .DisposeWith(CompositeDisposable);
        _subjectErrorHelper = this.WhenAnyValue(m => m.Subject)
                                  .Select(subject => MailRules.CheckSubject(subject?.Trim()))
                                  .ToProperty(this, t => t.SubjectError)
                                  .DisposeWith(CompositeDisposable);
        // The line is only shown with position fields.
        _positionLineErrorHelper = this.WhenAnyValue(m => m.PositionLine)
                                       .Select(line => MailRules.CheckPositionLine(line, hasPositionFields: true))
                                       .ToProperty(this, t => t.PositionLineError)
                                       .DisposeWith(CompositeDisposable);
        _textErrorHelper = this.WhenAnyValue(m => m.Text, m => m.HasPositions, MailRules.CheckText)
                               .ToProperty(this, t => t.TextError)
                               .DisposeWith(CompositeDisposable);
    }

    private void DisposeCommands()
    {
        _ = SaveCommand.DisposeWith(CompositeDisposable);
        _ = PreviewCommand.DisposeWith(CompositeDisposable);
        _ = CancelCommand.DisposeWith(CompositeDisposable);
        _ = ConfirmDiscardCommand.DisposeWith(CompositeDisposable);
        _ = KeepEditingCommand.DisposeWith(CompositeDisposable);
        _ = ClosePreviewCommand.DisposeWith(CompositeDisposable);
        _ = ShowHelpCommand.DisposeWith(CompositeDisposable);
        _ = CloseHelpCommand.DisposeWith(CompositeDisposable);
    }
}
