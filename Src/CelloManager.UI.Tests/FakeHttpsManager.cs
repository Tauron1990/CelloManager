// ReSharper disable All

using System.Reactive.Subjects;
using ColloManager.Services.Logic.Https;

namespace CelloManager.UI.Tests;

/// <summary>Delivers a prepared state and records the changes.</summary>
internal sealed class FakeHttpsManager : IHttpsManager, IDisposable
{
    public BehaviorSubject<HttpsStatus> Current { get; } = new(new HttpsStatus(HttpsState.Off, new HttpsSettings()));

    public HttpsResult Answer { get; set; } = HttpsResult.Done;

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    /// <summary>The names of the changes in their order.</summary>
    public List<string> Changes { get; } = [];

    public List<HttpsInput> Inputs { get; } = [];

    public IObservable<HttpsStatus> Status => Current;

    public void Change(Func<HttpsStatus, HttpsStatus> change) => Current.OnNext(change(Current.Value));

    public Task<HttpsResult> TurnOn(HttpsInput input)
    {
        Inputs.Add(input);
        return Record(nameof(TurnOn));
    }

    public Task<HttpsResult> TurnOff() => Record(nameof(TurnOff));

    public Task<HttpsResult> SetAllowHttp(bool isAllowed) => Record($"{nameof(SetAllowHttp)} {isAllowed}");

    public Task<HttpsResult> CreateRootCertificate() => Record(nameof(CreateRootCertificate));

    public void Dispose() => Current.Dispose();

    private Task<HttpsResult> Record(string change)
    {
        Changes.Add(change);
        return RequestError is null ? Task.FromResult(Answer) : Task.FromException<HttpsResult>(RequestError);
    }
}
