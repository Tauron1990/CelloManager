using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using DynamicData.Kernel;
using Microsoft.EntityFrameworkCore;

namespace CelloManager.Core.Data;

public static class DatabaseExtensions
{
    public static IOperatorProvider<TData> CreateOperations<TData, TDatabase>(
        this DataOperationManager manager,
        ErrorDispatcher errorDispatcher,
        Func<SpoolDataBase, DbSet<TDatabase>> setSelector,
        Func<TData, TDatabase> converter)
        where TData : IHasId
        where TDatabase : class
        => new OperatorProvider<TData, TDatabase>(manager, errorDispatcher, setSelector, converter);

    private sealed class OperatorProvider<TData, TDatabase>(
        DataOperationManager manager,
        ErrorDispatcher errorDispatcher,
        Func<SpoolDataBase, DbSet<TDatabase>> setSelector,
        Func<TData, TDatabase> converter) : IOperatorProvider<TData>
        where TData : IHasId
        where TDatabase : class
    {
        public async Task Replace(TData old, TData newData)
        {
            await EnqueueWorkItme(errorDispatcher, manager, setSelector, set =>
                                                                         {
                                                                             set.Remove(converter(old));
                                                                             set.Add(converter(newData));
                                                                         }).ConfigureAwait(false);
        }

        public async Task AddOrUpdate(Func<EntityId, Optional<TData>> valueSelector, TData data)
        {
            Optional<TData> value = valueSelector(data.Id);

            if(value.HasValue)
            {
                await EnqueueWorkItme(errorDispatcher, manager, setSelector, set => set.Update(converter(data))).ConfigureAwait(false);
            }
            else
            {
                await EnqueueWorkItme(errorDispatcher, manager, setSelector, set => set.Add(converter(data))).ConfigureAwait(false);
            }
        }

        public async Task<bool> Remove(TData data)
        {
            return await EnqueueWorkItme(errorDispatcher, manager, setSelector, set => set.Remove(converter(data))).ConfigureAwait(false) > 0;
        }

        private static async Task<int> EnqueueWorkItme(
            ErrorDispatcher errorDispatcher, DataOperationManager manager,
            Func<SpoolDataBase, DbSet<TDatabase>> setSelector, Action<DbSet<TDatabase>> op)
        {
            DatabaseWorkitem item = new(
                db =>
                {
                    DbSet<TDatabase> set = setSelector(db);
                    op(set);
                    return Task.CompletedTask;
                },
                errorDispatcher.Send);
            return await manager.RunItem(item).ConfigureAwait(false);
        }
    }
}

#pragma warning disable MA0048
public interface IOperatorProvider<TData>
    where TData : IHasId
#pragma warning restore MA0048
{
    Task Replace(TData old, TData newData);
    Task AddOrUpdate(Func<EntityId, Optional<TData>> valueSelector, TData data);
    Task<bool> Remove(TData data);
}