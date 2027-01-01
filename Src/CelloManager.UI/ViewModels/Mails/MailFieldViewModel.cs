using System.Collections.Immutable;
using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Mails;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Mails;

/// <summary>One field in the editor of a mail template.</summary>
public sealed partial class MailFieldViewModel : ViewModelBase
{
    // The placeholder that follows the label; null for an existing field, whose placeholder the texts already use.
    private string? _suggestion;

    private MailFieldViewModel(MailField field, string? suggestion, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
    {
        _suggestion = suggestion;
        Label = field.Label;
        Placeholder = field.Placeholder;
        UsedPlaceholder = field.Placeholder;
        Kind = field.Kind;
        IsRequired = field.IsRequired;
        OptionsText = string.Join('\n', field.Options);
        EnterDefault(field);
        FollowInput();
        ExplainInput();
        _ = FinishInputCommand.DisposeWith(CompositeDisposable);
    }

    public static IReadOnlyList<MailFieldKind> Kinds { get; } = Enum.GetValues<MailFieldKind>();

    [Reactive]
    public partial string? Label { get; set; }

    [Reactive]
    public partial string? Placeholder { get; set; }

    [Reactive]
    public partial MailFieldKind Kind { get; set; }

    [Reactive]
    public partial bool IsRequired { get; set; }

    /// <summary>One entry per line.</summary>
    [Reactive]
    public partial string? OptionsText { get; set; }

    /// <summary>The default of texts and choices.</summary>
    [Reactive]
    public partial string? DefaultText { get; set; }

    [Reactive]
    public partial decimal? DefaultNumber { get; set; }

    /// <summary>The default "Ja" of yes/no, or "heute" of a date.</summary>
    [Reactive]
    public partial bool IsDefaultOn { get; set; }

    /// <summary>Set by the editor, which knows all fields.</summary>
    [Reactive]
    public partial bool IsDuplicate { get; set; }

    [ObservableAsProperty]
    public partial string? LabelError { get; }

    [ObservableAsProperty]
    public partial string? PlaceholderError { get; }

    [ObservableAsProperty]
    public partial string? OptionsError { get; }

    [ObservableAsProperty]
    public partial string? DefaultError { get; }

    /// <summary>The last finished placeholder, which the texts use; empty for a new field.</summary>
    public string UsedPlaceholder { get; private set; }

    public string Title => string.IsNullOrWhiteSpace(Label) ? "Neues Feld" : $"Feld „{Label.Trim()}“";

    public static MailFieldViewModel CreateNew(ErrorDispatcher errorDispatcher)
        => new(new MailField(string.Empty, string.Empty, MailFieldKind.Text, IsRequired: false, string.Empty, []), string.Empty, errorDispatcher);

    public static MailFieldViewModel CreateExisting(MailField field, ErrorDispatcher errorDispatcher) => new(field, null, errorDispatcher);

    public static string GetKindName(MailFieldKind kind)
        => kind switch
        {
            MailFieldKind.Text => "Text",
            MailFieldKind.MultilineText => "Mehrzeiliger Text",
            MailFieldKind.Number => "Zahl",
            MailFieldKind.Choice => "Auswahl",
            MailFieldKind.Date => "Datum",
            MailFieldKind.YesNo => "Ja/Nein",
            _ => kind.ToString(),
        };

    public IObservable<Unit> ChangedInput()
        => this.WhenAnyValue(m => m.Label, m => m.Placeholder, m => m.Kind, m => m.IsRequired, (_, _, _, _) => Unit.Default)
               .Merge(this.WhenAnyValue(m => m.OptionsText, m => m.DefaultText, m => m.DefaultNumber, m => m.IsDefaultOn, (_, _, _, _) => Unit.Default));

    /// <summary>The entries of a choice without empty lines.</summary>
    public ImmutableList<string> ReadOptions()
        => [.. (OptionsText ?? string.Empty).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)];

    public MailField ToField()
        => new(
            Label?.Trim() ?? string.Empty,
            Placeholder?.Trim() ?? string.Empty,
            Kind,
            Kind != MailFieldKind.YesNo && IsRequired,
            ReadDefault(),
            Kind == MailFieldKind.Choice ? ReadOptions() : []);

    /// <summary>Takes over a finished placeholder. Returns false if it did not change or is not valid yet.</summary>
    public bool TryFinishPlaceholder(out string previous, out string current)
    {
        previous = UsedPlaceholder;
        current = Placeholder?.Trim() ?? string.Empty;
        if(string.Equals(previous, current, StringComparison.Ordinal) || GetPlaceholderError(current, IsDuplicate) is not null)
        {
            return false;
        }

        UsedPlaceholder = current;
        return true;
    }

    /// <summary>Executed when the user leaves the label or the placeholder; the editor listens to it.</summary>
    [ReactiveCommand]
    private static void FinishInput()
    {
    }

    private string ReadDefault()
        => Kind switch
        {
            MailFieldKind.Number => DefaultNumber?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            MailFieldKind.YesNo => IsDefaultOn ? MailField.Yes : string.Empty,
            MailFieldKind.Date => IsDefaultOn ? MailField.Today : string.Empty,
            _ => DefaultText ?? string.Empty,
        };

    private void EnterDefault(MailField field)
    {
        switch (field.Kind)
        {
            case MailFieldKind.Number:
                DefaultNumber = decimal.TryParse(field.DefaultValue, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal number) ? number : null;
                break;
            case MailFieldKind.Date:
                IsDefaultOn = string.Equals(field.DefaultValue, MailField.Today, StringComparison.Ordinal);
                break;
            case MailFieldKind.YesNo:
                IsDefaultOn = string.Equals(field.DefaultValue, MailField.Yes, StringComparison.Ordinal);
                break;
            default:
                DefaultText = field.DefaultValue;
                break;
        }
    }

    // Skips the start values, which are no changes.
    private void FollowInput()
    {
        this.WhenAnyValue(m => m.Label).Skip(1).Subscribe(SuggestPlaceholder).DisposeWith(CompositeDisposable);
        this.WhenAnyValue(m => m.Kind).Skip(1).Subscribe(_ => ClearDefault()).DisposeWith(CompositeDisposable);
    }

    // Follows the label until the placeholder is entered by hand.
    private void SuggestPlaceholder(string? label)
    {
        if(_suggestion is null || !string.Equals(Placeholder ?? string.Empty, _suggestion, StringComparison.Ordinal))
        {
            return;
        }

        _suggestion = MailRules.SuggestPlaceholder(label);
        Placeholder = _suggestion;
    }

    private void ClearDefault()
    {
        DefaultText = null;
        DefaultNumber = null;
        IsDefaultOn = false;
    }

    private void ExplainInput()
    {
        _labelErrorHelper = this.WhenAnyValue(m => m.Label)
                                .Select(label => MailRules.CheckLabel(label?.Trim()))
                                .ToProperty(this, t => t.LabelError)
                                .DisposeWith(CompositeDisposable);
        _placeholderErrorHelper = this.WhenAnyValue(m => m.Placeholder, m => m.IsDuplicate, GetPlaceholderError)
                                      .ToProperty(this, t => t.PlaceholderError)
                                      .DisposeWith(CompositeDisposable);
        _optionsErrorHelper = this.WhenAnyValue(m => m.Kind, m => m.OptionsText)
                                  .Select(_ => MailRules.CheckOptions(Kind, Kind == MailFieldKind.Choice ? ReadOptions() : []))
                                  .ToProperty(this, t => t.OptionsError)
                                  .DisposeWith(CompositeDisposable);
        _defaultErrorHelper = ChangedInput()
                             .Select(_ => MailRules.CheckDefault(ToField()))
                             .ToProperty(this, t => t.DefaultError)
                             .DisposeWith(CompositeDisposable);
    }

    private static string? GetPlaceholderError(string? placeholder, bool isDuplicate)
        => MailRules.CheckPlaceholder(placeholder?.Trim()) ?? (isDuplicate ? MailRules.DuplicatePlaceholder : null);
}
