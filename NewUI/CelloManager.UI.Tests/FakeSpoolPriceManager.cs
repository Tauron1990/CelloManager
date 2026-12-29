using System.Reactive.Subjects;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;

namespace CelloManager.UI.Tests;

/// <summary>Replays the latest total like the event stream of the client; there is no value before the first one arrives.</summary>
internal sealed class FakeSpoolPriceManager : ISpoolPriceManager, IDisposable
{
    public ReplaySubject<SpoolPrice> Total { get; } = new(1);

    public IObservable<SpoolPrice> CompledPrice => Total;

    public Task<Maybe<PriceDefinition>> Find(PriceName name) => throw new NotSupportedException();

    public Task Update(PriceDefinition definition) => throw new NotSupportedException();

    public void Dispose() => Total.Dispose();
}
