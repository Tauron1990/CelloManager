using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

public sealed partial class DeliveryViewModel : ViewModelBase
{
    private readonly Func<DeliveryViewModel, Task> _book;

    public DeliveryViewModel(PendingOrder order, ErrorDispatcher errorDispatcher, Func<DeliveryViewModel, Task> book)
        : base(errorDispatcher)
    {
        _book = book;
        Order = order;
        Positions = CreatePositions(order, errorDispatcher);
        foreach (DeliveryPositionViewModel position in Positions)
        {
            _ = position.DisposeWith(CompositeDisposable);
        }

        // StartWith also covers an order without positions.
        IObservable<Unit> changed = Positions.Select(position => position.WhenAnyValue(p => p.Delivered).Select(_ => Unit.Default))
                                             .Merge()
                                             .StartWith(Unit.Default);
        _isValidHelper = changed.Select(_ => Positions.All(position => position.IsValid))
                                .ToProperty(this, t => t.IsValid)
                                .DisposeWith(CompositeDisposable);
        _deviationHintHelper = changed.Select(_ => GetDeviationHint())
                                      .ToProperty(this, t => t.DeviationHint)
                                      .DisposeWith(CompositeDisposable);

        _ = BookCommand.DisposeWith(CompositeDisposable);
    }

    public PendingOrder Order { get; }

    public IReadOnlyList<DeliveryPositionViewModel> Positions { get; }

    [ObservableAsProperty]
    public partial bool IsValid { get; }

    [ObservableAsProperty]
    public partial string? DeviationHint { get; }

    [Reactive]
    public partial string? Message { get; set; }

    public ImmutableList<DeliveredSpool> ToDelivered()
        => [.. Positions.Select(position => new DeliveredSpool(position.SpoolId, SpoolAmount.From(position.Delivered ?? 0)))];

    [ReactiveCommand(CanExecute = nameof(CanBook))]
    private Task Book() => _book(this);

    private IObservable<bool> CanBook() => this.WhenAnyValue(m => m.IsValid);

    private string? GetDeviationHint()
    {
        int count = Positions.Count(position => position.IsDeviating);

        return count == 0 ? null : $"Abweichende Positionen: {count} von {Positions.Count}. Gebucht werden die gelieferten Mengen.";
    }

    private static IReadOnlyList<DeliveryPositionViewModel> CreatePositions(PendingOrder order, ErrorDispatcher errorDispatcher)
        =>
        [
            .. order.Spools
                    .SelectMany(list => list.Spools)
                    .GroupBy(spool => spool.SpoolId)
                    .Select(group => new DeliveryPositionViewModel(group.First(), group.Sum(spool => spool.Amount.Value), errorDispatcher))
                    .OrderBy(position => position.Label, StringComparer.CurrentCulture),
        ];
}
