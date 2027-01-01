using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.Orders;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>One row of the order levels.</summary>
public sealed partial class OrderLevelViewModel : ViewModelBase
{
    public OrderLevelViewModel(int? minNeed, int? missing, bool isFixed, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
    {
        MinNeed = minNeed;
        Missing = missing;
        IsFixed = isFixed;

        _minNeedErrorHelper = this.WhenAnyValue(m => m.MinNeed, m => m.IsDuplicate, GetMinNeedError)
                                  .ToProperty(this, t => t.MinNeedError)
                                  .DisposeWith(CompositeDisposable);
        _missingErrorHelper = this.WhenAnyValue(m => m.Missing)
                                  .Select(GetValueError)
                                  .ToProperty(this, t => t.MissingError)
                                  .DisposeWith(CompositeDisposable);
        _removeLabelHelper = this.WhenAnyValue(m => m.MinNeed)
                                 .Select(GetRemoveLabel)
                                 .ToProperty(this, t => t.RemoveLabel, string.Empty)
                                 .DisposeWith(CompositeDisposable);
    }

    /// <summary>True for the level from need 1 on, which can neither be moved nor removed.</summary>
    public bool IsFixed { get; }

    [Reactive]
    public partial int? MinNeed { get; set; }

    [Reactive]
    public partial int? Missing { get; set; }

    [Reactive]
    public partial bool IsDuplicate { get; set; }

    [ObservableAsProperty]
    public partial string? MinNeedError { get; }

    [ObservableAsProperty]
    public partial string? MissingError { get; }

    [ObservableAsProperty]
    public partial string RemoveLabel { get; }

    /// <summary>Returns null while a value is missing.</summary>
    public OrderLevel? ToLevel()
        => MinNeed is { } minNeed && Missing is { } missing ? new OrderLevel(minNeed, missing) : null;

    private static string? GetMinNeedError(int? minNeed, bool isDuplicate)
        => GetValueError(minNeed) ?? (isDuplicate ? "Diese Stufe gibt es schon." : null);

    private static string? GetValueError(int? value)
        => value switch
        {
            null => "Bitte einen Wert eingeben.",
            < 1 or > OrderLevelSettings.MaxValue => $"Der Wert muss zwischen 1 und {OrderLevelSettings.MaxValue} liegen.",
            _ => null,
        };

    private static string GetRemoveLabel(int? minNeed)
        => minNeed is null ? "Neue Stufe entfernen" : $"Stufe ab Bedarf {minNeed} entfernen";
}
