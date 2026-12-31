// ReSharper disable All

using System.Reactive.Subjects;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;

namespace CelloManager.UI.Tests;

/// <summary>Delivers a prepared state and counts the requests. By default the server has the version of the client.</summary>
internal sealed class FakeUpdateManager : IUpdateManager, IDisposable
{
    public static string ClientVersion { get; } = typeof(CelloManagerUI).Assembly.GetName().Version!.ToString(3);

    public BehaviorSubject<UpdateStatus> Current { get; } = new(new UpdateStatus(ClientVersion));

    public ErrorMessage? Rejection { get; set; }

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    public int Checks { get; private set; }

    public int Installations { get; private set; }

    public IObservable<UpdateStatus> Status => Current;

    public void Change(Func<UpdateStatus, UpdateStatus> change) => Current.OnNext(change(Current.Value));

    public Task Check()
    {
        Checks++;
        return RequestError is null ? Task.CompletedTask : Task.FromException(RequestError);
    }

    public Task<ErrorMessage?> Install()
    {
        Installations++;
        return RequestError is null ? Task.FromResult(Rejection) : Task.FromException<ErrorMessage?>(RequestError);
    }

    public void Dispose() => Current.Dispose();
}
