using System.Reactive.Linq;
using ColloManager.Services;
using DynamicData;

namespace CelloManager.Core.DataOperators;

internal sealed class TransformUpdate<TDestination, TSource, TKey>(
    IObservable<IChangeSet<TSource, TKey>> source,
    Func<TSource, TDestination> transformFactory)
    where TKey : notnull
    where TDestination : IUpdateAware<TSource>
    where TSource : notnull
{
    public IObservable<IChangeSet<TDestination, TKey>> Run()
    {
        return
            Observable.Create<IChangeSet<TDestination, TKey>>(
                o =>
                {
                    Dictionary<TKey, TDestination> elemnts = new();

                    return source
                          .Scan(
                               (ChangeAwareCache<TDestination, TKey>?)null,
                               (cache, changes) =>
                               {
                                   cache ??= new ChangeAwareCache<TDestination, TKey>(changes.Count);

                                   ApplyChanges(changes, elemnts, cache);

                                   return cache;
                               })
                          .NotNull()
                          .Select(cache => cache.CaptureChanges())
                          .NotEmpty()
                          .Subscribe(o);
                });
    }

    private void ApplyChanges(IChangeSet<TSource, TKey> changes, Dictionary<TKey, TDestination> elemnts, ChangeAwareCache<TDestination, TKey> cache)
    {
        foreach (Change<TSource, TKey> change in changes)
        {
            switch (change.Reason)
            {
                case ChangeReason.Add:
                    TDestination element = transformFactory(change.Current);
                    elemnts.Add(change.Key, element);
                    cache.AddOrUpdate(element, change.Key);
                    break;
                case ChangeReason.Remove:
                    elemnts.Remove(change.Key);
                    cache.Remove(change.Key);
                    break;
                case ChangeReason.Update:
                case ChangeReason.Refresh:
                    elemnts[change.Key].Update(change.Current);
                    cache.Refresh(change.Key);
                    break;
                default:
                    cache.Refresh(change.Key);
                    break;
            }
        }
    }
}