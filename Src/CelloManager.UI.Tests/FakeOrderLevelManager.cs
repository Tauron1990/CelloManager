// ReSharper disable All

using System.Reactive.Linq;
using System.Reactive.Subjects;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace CelloManager.UI.Tests;

/// <summary>Keeps the order levels in memory and records every request.</summary>
internal sealed class FakeOrderLevelManager : IOrderLevelManager, IDisposable
{
    public FakeOrderLevelManager() => Current.OnNext(new OrderLevelSettings([new(1, 1), new(3, 2), new(7, 3), new(10, 5)]));

    public ReplaySubject<OrderLevelSettings> Current { get; } = new(1);

    /// <summary>False until the server has answered; must be set before the page is opened.</summary>
    public bool IsConnected { get; set; } = true;

    /// <summary>The rejection of the server when the levels are saved.</summary>
    public ErrorMessage? Rejection { get; set; }

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    public List<OrderLevelSettings> Saved { get; } = [];

    public IObservable<OrderLevelSettings> Settings => IsConnected ? Current : Observable.Never<OrderLevelSettings>();

    public void Dispose() => Current.Dispose();

    public Task<ErrorMessage?> SaveSettings(OrderLevelSettings settings)
    {
        if(RequestError is not null)
        {
            return Task.FromException<ErrorMessage?>(RequestError);
        }

        if(Rejection is null)
        {
            Saved.Add(settings);
            Current.OnNext(new OrderLevelSettings([.. settings.Levels.OrderBy(level => level.MinNeed)]));
        }

        return Task.FromResult(Rejection);
    }
}
