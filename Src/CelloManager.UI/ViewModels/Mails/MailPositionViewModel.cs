using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Mails;

namespace CelloManager.UI.ViewModels.Mails;

/// <summary>One position in the form.</summary>
public sealed class MailPositionViewModel : ViewModelBase
{
    public MailPositionViewModel(ImmutableList<MailField> fields, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
        => Inputs = [.. fields.Select(field => new MailInputViewModel(field, errorDispatcher))];

    public ImmutableList<MailInputViewModel> Inputs { get; }

    public bool IsValid => Inputs.TrueForAll(input => input.IsValid);

    public IObservable<Unit> ChangedInput() => Inputs.Select(input => input.ChangedInput()).Merge();

    public MailPosition ToPosition() => new([.. Inputs.Select(input => input.ToValue())]);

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
    }
}
