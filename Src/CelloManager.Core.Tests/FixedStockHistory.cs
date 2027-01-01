// ReSharper disable All

using System.Reactive.Linq;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;

namespace CelloManager.Core.Tests;

/// <summary>The setting of a new installation, written out so that the tests do not depend on the default value of the application.</summary>
internal sealed class FixedStockHistory : IStockHistoryManager
{
    public IObservable<IChangeSet<StockHistoryFoil, EntityId>> Foils => throw new NotSupportedException();

    public IObservable<UndoSettings> Settings => Observable.Return(new UndoSettings(5));

    public Task<ErrorMessage?> SaveSettings(UndoSettings settings) => throw new NotSupportedException();

    public Task<StockMovementPage> GetMovements(StockMovementQuery query) => throw new NotSupportedException();
}
