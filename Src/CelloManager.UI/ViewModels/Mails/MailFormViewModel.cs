using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Linq;
using CelloManager.UI.ViewModels.Foil;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Mails;

/// <summary>The form of one template. It keeps the template that it was opened with.</summary>
public sealed partial class MailFormViewModel : ViewModelBase
{
    private readonly OrderMailViewModel _mail;
    private readonly ImmutableList<MailField> _positionFields;
    private readonly EntityId _templateId;
    private readonly IMailTemplateManager _templateManager;

    public MailFormViewModel(ErrorDispatcher errorDispatcher, IMailTemplateManager templateManager, OrderMailViewModel mail, MailTemplate template)
        : base(errorDispatcher)
    {
        _templateManager = templateManager;
        _mail = mail;
        _templateId = template.Id;
        _positionFields = template.PositionFields;
        Title = template.Name;
        Inputs = [.. template.Fields.Select(field => new MailInputViewModel(field, errorDispatcher))];
        HasPositions = !_positionFields.IsEmpty;
        Positions = HasPositions ? [CreatePosition()] : [];

        _ = AddPositionCommand.DisposeWith(CompositeDisposable);
        _ = RemovePositionCommand.DisposeWith(CompositeDisposable);
        _ = CreateMailCommand.DisposeWith(CompositeDisposable);
    }

    public string Title { get; }

    public ImmutableList<MailInputViewModel> Inputs { get; }

    public bool HasPositions { get; }

    [Reactive]
    public partial ImmutableList<MailPositionViewModel> Positions { get; private set; } = [];

    /// <summary>The reason why there is no mail.</summary>
    [Reactive]
    public partial string? Rejection { get; private set; }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if(!disposing)
        {
            return;
        }

        foreach (MailInputViewModel input in Inputs)
        {
            input.Dispose();
        }

        foreach (MailPositionViewModel position in Positions)
        {
            position.Dispose();
        }
    }

    [ReactiveCommand(CanExecute = nameof(CanAddPosition))]
    private void AddPosition() => Positions = Positions.Add(CreatePosition());

    [ReactiveCommand(CanExecute = nameof(CanRemovePosition))]
    private void RemovePosition(MailPositionViewModel position)
    {
        Positions = Positions.Remove(position);
        position.Dispose();
    }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    [ReactiveCommand(CanExecute = nameof(CanCreateMail))]
    private async Task CreateMail()
    {
        Rejection = null;
        MailInput input = new(
            [.. Inputs.Select(value => value.ToValue())],
            [.. Positions.Select(position => position.ToPosition())]);
        try
        {
            switch (await _templateManager.CreateMail(_templateId, input).ConfigureAwait(true))
            {
                case OrderMail mail:
                    _mail.Show(mail);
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

    private MailPositionViewModel CreatePosition() => new(_positionFields, ErrorDispatcher);

    private IObservable<bool> CanAddPosition()
        => this.WhenAnyValue(m => m.Positions).Select(positions => positions.Count < MailTemplate.MaxPositions);

    private IObservable<bool> CanRemovePosition() => this.WhenAnyValue(m => m.Positions).Select(positions => positions.Count > 1);

    private IObservable<bool> CanCreateMail()
        => Inputs.Select(input => input.ChangedInput())
                 .Merge()
                 .Merge(Observable.Switch(this.WhenAnyValue(m => m.Positions)
                                              .Select(positions => positions.Select(position => position.ChangedInput()).Merge().StartWith(Unit.Default))))
                 .Select(_ => Inputs.TrueForAll(input => input.IsValid) && Positions.TrueForAll(position => position.IsValid));
}
