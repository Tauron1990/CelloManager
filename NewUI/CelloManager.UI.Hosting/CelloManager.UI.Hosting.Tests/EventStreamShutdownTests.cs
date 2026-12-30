// ReSharper disable All
using System.Reactive.Linq;
using System.Reflection;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Uses Kestrel, because the in-memory test server does not wait for open requests like the real server.</summary>
public sealed class EventStreamShutdownTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(8);

    [Fact]
    public async Task OpenEventStreams_EndCleanlyAndDoNotDelayTheShutdown()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using IsolatedHostFactory factory = new(DispatchProxy.Create<ISpoolManager, EventSpoolManager>());
        factory.UseKestrel(0);
        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage first = await Open(client);
        using HttpResponseMessage second = await Open(client);
        using StreamReader firstReader = new(await first.Content.ReadAsStreamAsync(cancellationToken));
        using StreamReader secondReader = new(await second.Content.ReadAsStreamAsync(cancellationToken));
        await WaitForSpoolAmount(firstReader);
        await WaitForSpoolAmount(secondReader);

        Task stop = factory.Services.GetRequiredService<IHost>().StopAsync(cancellationToken);

        // An aborted connection would throw here instead of ending the stream.
        await Task.WhenAll(firstReader.ReadToEndAsync(cancellationToken), secondReader.ReadToEndAsync(cancellationToken)).WaitAsync(Limit, cancellationToken);
        await stop.WaitAsync(Limit, cancellationToken);
    }

    private static Task<HttpResponseMessage> Open(HttpClient client)
        => client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken)
                 .WaitAsync(Limit, TestContext.Current.CancellationToken);

    private static async Task WaitForSpoolAmount(StreamReader reader)
    {
        string? line;
        do
        {
            line = await reader.ReadLineAsync(TestContext.Current.CancellationToken).AsTask().WaitAsync(Limit, TestContext.Current.CancellationToken);
            Assert.NotNull(line);
        } while (!line.Contains(SsEventNames.SpoolAmount, StringComparison.Ordinal));
    }

    private class EventSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod?.Name switch
            {
                $"get_{nameof(ISpoolManager.CurrentSpools)}" => Observable.Never<IChangeSet<ReadySpoolModel, EntityId>>(),
                $"get_{nameof(ISpoolManager.KnowenCategorys)}" => Observable.Never<IChangeSet<SpoolCategory, SpoolCategory>>(),
                $"get_{nameof(ISpoolManager.Count)}" => Observable.Return((SpoolAmount)3).Concat(Observable.Never<SpoolAmount>()),
                _ => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}"),
            };
    }
}