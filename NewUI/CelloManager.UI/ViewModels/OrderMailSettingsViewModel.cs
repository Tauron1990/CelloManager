using System.Net.Mail;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels;

public sealed partial class OrderMailSettingsViewModel : ViewModelBase
{
    private readonly IOrderMailManager _orderMailManager;

    // The settings on which the input is based; a difference means unsaved input.
    private OrderMailSettings? _loaded;

    public OrderMailSettingsViewModel(ErrorDispatcher errorDispatcher, IOrderMailManager orderMailManager)
        : base(errorDispatcher)
    {
        _orderMailManager = orderMailManager;
        Recipient = Subject = Salutation = Template = string.Empty;

        _recipientErrorHelper = this.WhenAnyValue(m => m.Recipient)
                                    .Select(GetRecipientError)
                                    .ToProperty(this, t => t.RecipientError)
                                    .DisposeWith(CompositeDisposable);
        _subjectErrorHelper = this.WhenAnyValue(m => m.Subject)
                                  .Select(GetSubjectError)
                                  .ToProperty(this, t => t.SubjectError)
                                  .DisposeWith(CompositeDisposable);
        _salutationErrorHelper = this.WhenAnyValue(m => m.Salutation)
                                     .Select(GetSalutationError)
                                     .ToProperty(this, t => t.SalutationError)
                                     .DisposeWith(CompositeDisposable);
        _templateErrorHelper = this.WhenAnyValue(m => m.Template)
                                   .Select(GetTemplateError)
                                   .ToProperty(this, t => t.TemplateError)
                                   .DisposeWith(CompositeDisposable);

        _ = SaveCommand.DisposeWith(CompositeDisposable);
        orderMailManager.Settings.Subscribe(Receive).DisposeWith(CompositeDisposable);
    }

    [Reactive]
    public partial string? Recipient { get; set; }

    [Reactive]
    public partial string? Subject { get; set; }

    [Reactive]
    public partial string? Salutation { get; set; }

    [Reactive]
    public partial string? Template { get; set; }

    [Reactive]
    public partial bool OpenOnOrder { get; set; }

    [ObservableAsProperty]
    public partial string? RecipientError { get; }

    [ObservableAsProperty]
    public partial string? SubjectError { get; }

    [ObservableAsProperty]
    public partial string? SalutationError { get; }

    [ObservableAsProperty]
    public partial string? TemplateError { get; }

    /// <summary>False until the server has sent the settings; saving before would overwrite them.</summary>
    [Reactive]
    public partial bool IsLoaded { get; private set; }

    [Reactive]
    public partial string? Message { get; private set; }

    /// <summary>The reason why the server rejected the input.</summary>
    [Reactive]
    public partial string? Rejection { get; private set; }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        Message = null;
        Rejection = null;
        Recipient = Recipient?.Trim();
        Subject = Subject?.Trim();
        OrderMailSettings settings = ReadInput();
        try
        {
            if(await _orderMailManager.SaveSettings(settings).ConfigureAwait(true) is { } error)
            {
                Rejection = error.Message;
                return;
            }

            _loaded = settings;
            Message = "Die E-Mail-Einstellungen wurden gespeichert.";
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
    }

    private IObservable<bool> CanSave()
        => this.WhenAnyValue(m => m.IsLoaded).CombineLatest(this.WhenAnyValue(m => m.Recipient),
            this.WhenAnyValue(m => m.Subject),
            this.WhenAnyValue(m => m.Salutation),
            this.WhenAnyValue(m => m.Template),
            (isLoaded, recipient, subject, salutation, template) => isLoaded
                                                                 && GetRecipientError(recipient) is null
                                                                 && GetSubjectError(subject) is null
                                                                 && GetSalutationError(salutation) is null
                                                                 && GetTemplateError(template) is null);

    // Another browser may save at any time, which must not discard what is being typed here.
    private void Receive(OrderMailSettings settings)
    {
        if(_loaded is not null && ReadInput() != _loaded)
        {
            return;
        }

        if(settings != _loaded)
        {
            Message = null;
        }

        _loaded = settings;
        Recipient = settings.Recipient;
        Subject = settings.Subject;
        Salutation = settings.Salutation;
        Template = settings.Template;
        OpenOnOrder = settings.OpenOnOrder;
        IsLoaded = true;
    }

    private OrderMailSettings ReadInput()
        => new(Recipient ?? string.Empty, Subject ?? string.Empty, Salutation ?? string.Empty, Template ?? string.Empty, OpenOnOrder);

    private static string? GetRecipientError(string? recipient)
    {
        string trimmed = recipient?.Trim() ?? string.Empty;

        // The comparison excludes display names; the server checks the address again.
        return trimmed.Length == 0 || MailAddress.TryCreate(trimmed, out MailAddress? address) && string.Equals(address.Address, trimmed, StringComparison.OrdinalIgnoreCase)
            ? null
            : "Bitte genau eine E-Mail-Adresse eingeben oder das Feld leer lassen.";
    }

    private static string? GetSubjectError(string? subject)
        => string.IsNullOrWhiteSpace(subject) ? "Bitte einen Betreff eingeben." : GetLengthError(subject, OrderMailSettings.MaxLineLength);

    private static string? GetSalutationError(string? salutation) => GetLengthError(salutation, OrderMailSettings.MaxLineLength);

    private static string? GetTemplateError(string? template)
        => string.IsNullOrWhiteSpace(template) ? "Bitte eine Textvorlage eingeben." : GetLengthError(template, OrderMailSettings.MaxTemplateLength);

    private static string? GetLengthError(string? text, int limit)
        => text?.Length > limit ? $"Es sind höchstens {limit} Zeichen erlaubt." : null;
}
