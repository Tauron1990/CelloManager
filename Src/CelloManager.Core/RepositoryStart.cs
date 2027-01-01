namespace CelloManager.Core;

/// <summary>Signals that the repositories are loaded. EverTask may catch up on a missed task before that.</summary>
public sealed class RepositoryStart
{
    private readonly TaskCompletionSource _completed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Completed => _completed.Task;

    public void Complete() => _completed.TrySetResult();
}
