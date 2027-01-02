// ReSharper disable All
using System.Reactive;
using System.Reactive.Subjects;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;

namespace CelloManager.UI.Tests;

/// <summary>Replays the latest total like the event stream of the client; there is no value before the first one arrives.</summary>
internal sealed class FakeSpoolPriceManager : ISpoolPriceManager, IDisposable
{
    public ReplaySubject<SpoolPrice> Total { get; } = new(1);

    /// <summary>The lengths of the rolls; there is no list before the server has sent one.</summary>
    public ReplaySubject<RollLengthList> CurrentRollLengths { get; } = new(1);

    public Dictionary<string, PriceDefinition> Prices { get; } = new(StringComparer.Ordinal);

    /// <summary>Requests for these categories stay open until the test completes them.</summary>
    public Dictionary<string, TaskCompletionSource<Maybe<PriceDefinition>>> PendingFinds { get; } = new(StringComparer.Ordinal);

    public List<PriceDefinition> Updated { get; } = [];

    public Exception? FindError { get; set; }

    public Exception? UpdateError { get; set; }

    public void Dispose()
    {
        Total.Dispose();
        CurrentRollLengths.Dispose();
    }

    public IObservable<SpoolPrice> CompledPrice => Total;

    public IObservable<RollLengthList> RollLengths => CurrentRollLengths;

    public Task<Maybe<PriceDefinition>> Find(PriceName name)
    {
        if(FindError is not null)
        {
            return Task.FromException<Maybe<PriceDefinition>>(FindError);
        }

        if(PendingFinds.TryGetValue(name.Value, out TaskCompletionSource<Maybe<PriceDefinition>>? pending))
        {
            return pending.Task;
        }

        Maybe<PriceDefinition> result = Unit.Default;
        if(Prices.TryGetValue(name.Value, out PriceDefinition? definition))
        {
            result = definition;
        }

        return Task.FromResult(result);
    }

    public Task Update(PriceDefinition definition)
    {
        if(UpdateError is not null)
        {
            return Task.FromException(UpdateError);
        }

        Updated.Add(definition);
        Prices[definition.Name.Value] = definition;
        return Task.CompletedTask;
    }
}