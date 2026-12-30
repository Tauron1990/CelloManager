// ReSharper disable All

using CelloManager.Core.Logic.Logging;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Logging;
using DynamicData;
using Xunit;

namespace CelloManager.Core.Tests;

public sealed class ServerLogManagerTests
{
    [Fact]
    public async Task LateSubscriberReceivesEarlierAndNewEntries()
    {
        ServerLogManager manager = new();
        manager.Add(Entry(1));
        using IObservableCache<LogEntry, EntityId> log = manager.Entries.AsObservableCache();

        await WaitUntil(() => log.Count == 1);
        manager.Add(Entry(2));

        await WaitUntil(() => log.Count == 2);
    }

    [Fact]
    public async Task OnlyTheLatestEntriesAreKept()
    {
        ServerLogManager manager = new();
        using IObservableCache<LogEntry, EntityId> connected = manager.Entries.AsObservableCache();
        for (int number = 1; number <= ServerLogManager.MaxEntries + 5; number++)
        {
            manager.Add(Entry(number));
        }

        using IObservableCache<LogEntry, EntityId> late = manager.Entries.AsObservableCache();
        string[] expected = [.. Enumerable.Range(6, ServerLogManager.MaxEntries).Select(number => number.ToString())];

        await WaitUntil(() => Messages(connected).SequenceEqual(expected) && Messages(late).SequenceEqual(expected));
    }

    [Fact]
    public async Task ParallelEntriesRespectTheLimit()
    {
        ServerLogManager manager = new();
        using IObservableCache<LogEntry, EntityId> log = manager.Entries.AsObservableCache();

        Parallel.For(0, 1000, number => manager.Add(Entry(number)));
        LogEntry last = Entry(5000);
        manager.Add(last);

        await WaitUntil(() => log.Lookup(last.Id).HasValue);
        Assert.Equal(ServerLogManager.MaxEntries, log.Count);
    }

    [Fact]
    public async Task SubscriberThatLogsDoesNotBlockTheCaller()
    {
        ServerLogManager manager = new();
        int calls = 0;
        using IDisposable subscription = manager.Entries.Subscribe(_ =>
                                                                   {
                                                                       if(Interlocked.Increment(ref calls) == 1)
                                                                       {
                                                                           Task.Run(() => manager.Add(Entry(2)), TestContext.Current.CancellationToken).Wait(TimeSpan.FromSeconds(5));
                                                                       }
                                                                   });

        await Task.Run(() => manager.Add(Entry(1)), TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);

        await WaitUntil(() => Volatile.Read(ref calls) == 2);
    }

    private static IEnumerable<string> Messages(IObservableCache<LogEntry, EntityId> log)
        => log.Items.OrderBy(entry => entry.Time).Select(entry => entry.Message);

    private static LogEntry Entry(int number)
        => new(EntityId.CreateNew(), DateTimeOffset.UnixEpoch.AddSeconds(number), LogSeverity.Error, "Test", number.ToString());

    private static async Task WaitUntil(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The expected state was not reached in time");
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }
}
