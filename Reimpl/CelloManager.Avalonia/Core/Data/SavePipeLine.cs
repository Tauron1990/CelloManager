#pragma warning disable S125
/*
 using System;
using System.Threading.Tasks;
using CelloManager.Data;
using DynamicData;
using Microsoft.EntityFrameworkCore;

namespace CelloManager.Core.Data;

public static class SavePipeline
{
    public static IDisposable CreateSavePipeLine<TData, TDatabase>(
        this DataOperationManager manager,
        ErrorDispatcher errorDispatcher,
        SourceCache<TData, EntityId> cache,
        Func<SpoolDataBase, DbSet<TDatabase>> setSelector,
        Func<TData, TDatabase> converter)
        where TData : IHasId
        where TDatabase : class
    {
        IObservable<IChangeSet<TData, EntityId>> data = cache.Connect();
        if (cache.Count != 0)
        {
            data = data.SkipInitial();
        }

        return data
              .OnItemRemoved(r => EnqueueWorkItme(set => set.Remove(converter(r))))
              .OnItemAdded(a => EnqueueWorkItme(set => set.Add(converter(a))))
              .OnItemUpdated((u, _) => EnqueueWorkItme(set => set.Update(converter(u))))
              .DurableSubscribe(errorDispatcher);

        void EnqueueWorkItme(Action<DbSet<TDatabase>> op)
        {
            DatabaseWorkitem item = new(
                db =>
                {
                    DbSet<TDatabase> set = setSelector(db);
                    op(set);
                    return Task.CompletedTask;
                },
                errorDispatcher.Send);
            manager.RunItem(item);
        }
    }
}*/
#pragma warning restore S125
