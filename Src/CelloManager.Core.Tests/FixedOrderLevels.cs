// ReSharper disable All

using System.Reactive.Linq;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace CelloManager.Core.Tests;

/// <summary>The levels of a new installation, written out so that the tests do not depend on the default values of the application.</summary>
internal sealed class FixedOrderLevels : IOrderLevelManager
{
    public IObservable<OrderLevelSettings> Settings => Observable.Return(new OrderLevelSettings([new(1, 1), new(3, 2), new(7, 3), new(10, 5)]));

    public Task<ErrorMessage?> SaveSettings(OrderLevelSettings settings) => throw new NotSupportedException();
}
