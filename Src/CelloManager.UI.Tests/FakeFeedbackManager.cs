// ReSharper disable All

using System.Reactive.Linq;
using System.Reactive.Subjects;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;

namespace CelloManager.UI.Tests;

/// <summary>Keeps feedback in memory and answers like the server does.</summary>
internal sealed class FakeFeedbackManager : IFeedbackManager, IDisposable
{
    public FakeFeedbackManager() => Current.OnNext(FeedbackRetention.Default);

    public SourceCache<FeedbackEntry, EntityId> Stored { get; } = new(entry => entry.Id);

    public ReplaySubject<FeedbackRetention> Current { get; } = new(1);

    public FeedbackAccess Access { get; set; }

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    /// <summary>The rejection of the server when feedback is submitted.</summary>
    public ErrorMessage? Rejection { get; set; }

    /// <summary>Delays the answer to a submission.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public int Expiring { get; set; }

    public List<FeedbackSubmission> Submitted { get; } = [];

    public List<FeedbackRetention> Saved { get; } = [];

    public IObservable<IChangeSet<FeedbackEntry, EntityId>> Entries => Stored.Connect();

    public IObservable<FeedbackRetention> Retention => Current;

    public void Dispose()
    {
        Stored.Dispose();
        Current.Dispose();
    }

    public Task<FeedbackAccess> GetAccess() => Answer(() => Access);

    public async Task<ErrorMessage?> Submit(FeedbackSubmission submission)
    {
        Submitted.Add(submission);
        if(Gate is not null)
        {
            await Gate.Task;
        }

        return await Answer(() => Rejection);
    }

    public Task<FeedbackResult> Update(EntityId id, FeedbackState state, string? answer)
        => Change(id, entry => Stored.AddOrUpdate(entry.Change(state, answer, DateTimeOffset.UnixEpoch)));

    public Task<FeedbackResult> Delete(EntityId id) => Change(id, entry => Stored.Remove(entry));

    public Task<FeedbackResult> SaveRetention(FeedbackRetention retention)
        => Answer(() =>
                  {
                      if(Access != FeedbackAccess.ServerPc)
                      {
                          return FeedbackResult.Forbidden;
                      }

                      Saved.Add(retention);
                      Current.OnNext(retention);
                      return FeedbackResult.Done;
                  });

    public Task<int> CountExpiring(FeedbackRetention retention) => Answer(() => Expiring);

    private Task<FeedbackResult> Change(EntityId id, Action<FeedbackEntry> change)
        => Answer(() =>
                  {
                      if(Access != FeedbackAccess.ServerPc)
                      {
                          return FeedbackResult.Forbidden;
                      }

                      if(Stored.Lookup(id) is not { HasValue: true, Value: var entry })
                      {
                          return FeedbackResult.NotFound;
                      }

                      change(entry);
                      return FeedbackResult.Done;
                  });

    private Task<T> Answer<T>(Func<T> answer) => RequestError is null ? Task.FromResult(answer()) : Task.FromException<T>(RequestError);
}
