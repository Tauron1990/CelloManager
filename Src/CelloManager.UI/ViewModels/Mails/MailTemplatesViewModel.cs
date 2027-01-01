using System.Collections.Immutable;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using CelloManager.UI.ViewModels.Foil;
using ColloManager.Services;
using ColloManager.Services.Logic.Mails;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Mails;

/// <summary>The page of the mail templates.</summary>
public sealed partial class MailTemplatesViewModel : ViewModelBase
{
    private readonly SerialDisposable _currentEditor = new();
    private readonly SerialDisposable _currentForm = new();
    private readonly OrderMailViewModel _mail;
    private readonly IMailTemplateManager _templateManager;

    public MailTemplatesViewModel(ErrorDispatcher errorDispatcher, IMailTemplateManager templateManager, OrderMailViewModel mail)
        : base(errorDispatcher)
    {
        _templateManager = templateManager;
        _mail = mail;
        _ = _currentEditor.DisposeWith(CompositeDisposable);
        _ = _currentForm.DisposeWith(CompositeDisposable);

        DisposeCommands();
        templateManager.Templates.ObserveOnUserInterface().Subscribe(Receive).DisposeWith(CompositeDisposable);
    }

    /// <summary>Sorted by name.</summary>
    [Reactive]
    public partial ImmutableList<MailTemplate> Templates { get; private set; } = [];

    /// <summary>False until the server has sent the templates.</summary>
    [Reactive]
    public partial bool IsLoaded { get; private set; }

    [Reactive]
    public partial bool IsUnreadable { get; private set; }

    [Reactive]
    public partial MailTemplateEditorViewModel? Editor { get; private set; }

    [Reactive]
    public partial MailFormViewModel? Form { get; private set; }

    [Reactive]
    public partial bool IsFormOpen { get; set; }

    [Reactive]
    public partial MailTemplate? PendingDelete { get; private set; }

    [Reactive]
    public partial bool IsDeleteDialogOpen { get; set; }

    public static string GetRecipientText(MailTemplate template) => template.Recipient.Length == 0 ? "kein Empfänger" : template.Recipient;

    /// <summary>The view model outlives the page, but leaving the page discards the input.</summary>
    public void Reset()
    {
        IsFormOpen = false;
        IsDeleteDialogOpen = false;
        PendingDelete = null;
        Editor = null;
        Form = null;
        _currentEditor.Disposable = null;
        _currentForm.Disposable = null;
    }

    [ReactiveCommand(CanExecute = nameof(CanCreate))]
    private void Create() => Open(MailTemplate.CreateExample());

    [ReactiveCommand]
    private void Edit(MailTemplate template) => Open(template);

    [ReactiveCommand]
    private void Use(MailTemplate template)
    {
        MailFormViewModel form = new(ErrorDispatcher, _templateManager, _mail, template);
        Form = form;
        _currentForm.Disposable = form;
        IsFormOpen = true;
    }

    [ReactiveCommand]
    private void CloseForm() => IsFormOpen = false;

    [ReactiveCommand]
    private void Delete(MailTemplate template)
    {
        PendingDelete = template;
        IsDeleteDialogOpen = true;
    }

    [ReactiveCommand]
    private void CancelDelete() => IsDeleteDialogOpen = false;

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand]
    private async Task ConfirmDelete()
    {
        if(PendingDelete is not { } template)
        {
            return;
        }

        IsDeleteDialogOpen = false;
        try
        {
            // A template that another browser deleted already needs no message.
            _ = await _templateManager.Delete(template.Id).ConfigureAwait(true);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    // The previous one is disposed only now, because closing happens in one of its commands.
    private void Open(MailTemplate template)
    {
        MailTemplateEditorViewModel? editor = null;
        editor = new MailTemplateEditorViewModel(ErrorDispatcher, _templateManager, template, () => Close(editor));
        Editor = editor;
        _currentEditor.Disposable = editor;
    }

    // A late answer to saving must not close an editor that was opened in the meantime.
    private void Close(MailTemplateEditorViewModel? editor)
    {
        if(ReferenceEquals(Editor, editor))
        {
            Editor = null;
        }
    }

    private IObservable<bool> CanCreate()
        => this.WhenAnyValue(
            m => m.IsLoaded,
            m => m.IsUnreadable,
            m => m.Templates,
            (isLoaded, isUnreadable, templates) => isLoaded && !isUnreadable && templates.Count < MailTemplateList.MaxTemplates);

    private void Receive(MailTemplateList list)
    {
        Templates = [.. list.Templates.OrderBy(template => template.Name, StringComparer.CurrentCultureIgnoreCase)];
        IsUnreadable = !list.IsReadable;
        IsLoaded = true;
    }

    private void DisposeCommands()
    {
        _ = CreateCommand.DisposeWith(CompositeDisposable);
        _ = EditCommand.DisposeWith(CompositeDisposable);
        _ = UseCommand.DisposeWith(CompositeDisposable);
        _ = CloseFormCommand.DisposeWith(CompositeDisposable);
        _ = DeleteCommand.DisposeWith(CompositeDisposable);
        _ = CancelDeleteCommand.DisposeWith(CompositeDisposable);
        _ = ConfirmDeleteCommand.DisposeWith(CompositeDisposable);
    }
}
