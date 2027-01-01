using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Mails;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Mails;

/// <summary>The input of one field in the form.</summary>
public sealed partial class MailInputViewModel : ViewModelBase
{
    public MailInputViewModel(MailField field, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
    {
        Field = field;
        EnterDefault();
        _errorHelper = ChangedInput()
                      .Select(_ => CheckInput())
                      .ToProperty(this, t => t.Error)
                      .DisposeWith(CompositeDisposable);
    }

    public MailField Field { get; }

    /// <summary>Texts, the choice, and a date as yyyy-MM-dd.</summary>
    [Reactive]
    public partial string? Text { get; set; }

    [Reactive]
    public partial decimal? Number { get; set; }

    [Reactive]
    public partial bool IsOn { get; set; }

    [ObservableAsProperty]
    public partial string? Error { get; }

    // Computed directly, because the error is updated by a separate subscription.
    public bool IsValid => CheckInput() is null;

    public IObservable<Unit> ChangedInput() => this.WhenAnyValue(m => m.Text, m => m.Number, m => m.IsOn, (_, _, _) => Unit.Default);

    public MailValue ToValue()
        => new(
            Field.Placeholder,
            Field.Kind,
            Field.Kind switch
            {
                MailFieldKind.Number => Number?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                MailFieldKind.YesNo => IsOn ? MailField.Yes : MailField.No,
                _ => Text ?? string.Empty,
            });

    private string? CheckInput() => MailRules.CheckValue(Field, ToValue().Value);

    private void EnterDefault()
    {
        switch (Field.Kind)
        {
            case MailFieldKind.Number:
                Number = decimal.TryParse(Field.DefaultValue, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal number) ? number : null;
                break;
            case MailFieldKind.YesNo:
                IsOn = string.Equals(Field.DefaultValue, MailField.Yes, StringComparison.Ordinal);
                break;
            case MailFieldKind.Date:
                Text = string.Equals(Field.DefaultValue, MailField.Today, StringComparison.Ordinal) ? DateTime.Now.ToString(MailRules.DateFormat, CultureInfo.InvariantCulture) : null;
                break;
            default:
                Text = Field.DefaultValue.Length == 0 ? null : Field.DefaultValue;
                break;
        }
    }
}
