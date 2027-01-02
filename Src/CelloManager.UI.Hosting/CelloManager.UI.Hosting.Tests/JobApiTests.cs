// ReSharper disable All

using System.Collections.Immutable;
using System.Net;
using System.Reactive.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Serialization;
using DynamicData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Runs the registered client proxy for jobs against the real endpoints, manager and database.</summary>
public sealed class JobApiTests : IAsyncDisposable
{
    private const string Id = "810843a9-a195-45eb-859d-2def0b8b059d";
    private const string Part = $$"""{"id":"{{Id}}","label":null,"foilName":"50","foilCategory":"Matt","sides":1,"width":70,"length":100,"sheets":1}""";
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(8);

    private readonly IsolatedHostFactory _factory = new(DispatchProxy.Create<ISpoolManager, QuietSpoolManager>());
    private readonly List<IAsyncDisposable> _disposables = [];

    [Fact]
    public async Task ClientCanDoEverything()
    {
        IJobManager client = CreateClient();
        Job job = CreateJob("4711");

        Assert.Equal(JobResult.Done(false), await client.Create(new SaveJobRequest(job, [])));
        Assert.Equal(JobResult.Done(false), await client.Create(new SaveJobRequest(job, [])));
        Job changed = job with { Version = EntityId.CreateNew(), Name = "4712", Customer = "Müller & Söhne" };
        Assert.Equal(JobResult.Done(false), await client.Update(new SaveJobRequest(changed, [job.Version])));
        Assert.Equal(JobResult.Done(true), await client.CompletePart(job.Id, job.Parts[0].Id));

        CompletedJobs completed = await client.GetCompleted(50);
        Assert.False(completed.HasOlder);
        Job stored = Assert.Single(completed.Jobs);
        Assert.Equal(("4712", "Müller & Söhne", job.DueDate, JobUrgency.Urgent), (stored.Name, stored.Customer, stored.DueDate, stored.Urgency));
        Assert.NotNull(stored.Completed);
        Assert.Equal(job.Parts[0] with { Completed = stored.Completed }, Assert.Single(stored.Parts));

        Assert.Equal(JobResult.Done(false), await client.ReopenPart(job.Id, job.Parts[0].Id));
        Assert.Empty((await client.GetCompleted(50)).Jobs);
        Assert.True(await client.Delete(job.Id));
        Assert.Equal(0, await client.CountExpiring(new JobRetention(1)));
        Assert.Null(await client.SaveRetention(new JobRetention(7)));
    }

    [Fact]
    public async Task ReasonOfARejection_ReachesTheClient()
    {
        IJobManager client = CreateClient();
        Job job = CreateJob("4711");
        await client.Create(new SaveJobRequest(job, []));

        Assert.Equal(JobResult.Changed, await client.Update(new SaveJobRequest(job with { Version = EntityId.CreateNew() }, [EntityId.CreateNew()])));
        Assert.Equal(JobResult.Invalid("Bitte eine Nummer oder einen Namen eingeben."), await client.Update(new SaveJobRequest(job with { Version = EntityId.CreateNew(), Name = " " }, [job.Version])));
        await client.CompletePart(job.Id, job.Parts[0].Id);
        Assert.Equal(JobResult.AlreadyCompleted, await client.Update(new SaveJobRequest(job with { Version = EntityId.CreateNew() }, [job.Version])));
        await client.Delete(job.Id);
        Assert.Equal(JobResult.NotFound, await client.Update(new SaveJobRequest(job with { Version = EntityId.CreateNew() }, [job.Version])));
        Assert.Equal(JobResult.NotFound, await client.CompletePart(job.Id, job.Parts[0].Id));
        Assert.Equal(JobResult.NotFound, await client.ReopenPart(job.Id, job.Parts[0].Id));
        Assert.False(await client.Delete(job.Id));
        Assert.Equal("Der Wert muss zwischen 1 und 120 liegen.", (await client.SaveRetention(new JobRetention(0)))?.Message);
    }

    [Theory]
    [InlineData("POST", "create", "{}")]
    [InlineData("PUT", "update", "{}")]
    [InlineData("POST", "create", $$$"""{"job":{"id":"{{{Id}}}","version":"{{{Id}}}","name":null,"dueDate":"2027-01-08","urgency":"Rush","parts":[]},"basedOn":[]}""")]
    [InlineData("POST", "create", $$$"""{"job":{"id":"{{{Id}}}","version":"{{{Id}}}","name":"x","dueDate":"2027-01-08","urgency":"Rush","parts":[{"id":"{{{Id}}}"}]},"basedOn":[]}""")]
    [InlineData("POST", "create", $$$"""{"job":{"id":"{{{Id}}}","version":"{{{Id}}}","name":"x","urgency":"Rush","parts":[{{{Part}}}]},"basedOn":[]}""")]
    [InlineData("POST", "create", $$$"""{"job":{"id":"{{{Id}}}","version":"{{{Id}}}","name":"x","dueDate":"2027-02-30","urgency":"Rush","parts":[{{{Part}}}]},"basedOn":[]}""")]
    [InlineData("POST", "create", $$$"""{"job":{"id":"{{{Id}}}","version":"{{{Id}}}","name":"x","dueDate":"2027-01-08","urgency":"Unknown","parts":[{{{Part}}}]},"basedOn":[]}""")]
    [InlineData("POST", "create", $$$"""{"job":{"id":"{{{Id}}}","version":"{{{Id}}}","name":"x","dueDate":"2027-01-08","urgency":"Rush","parts":[{{{Part}}}]}}""")]
    [InlineData("PUT", "complete/no-id/no-id", null)]
    [InlineData("PUT", "reopen/no-id/no-id", null)]
    [InlineData("PUT", "retention", "{}")]
    [InlineData("PUT", "consumption", "{}")]
    [InlineData("PUT", "consumption", "null")]
    [InlineData("PUT", "consumption", """{"wastePercent":null}""")]
    [InlineData("PUT", "consumption", """{"wastePercent":"viel"}""")]
    [InlineData("DELETE", "delete/no-id", null)]
    public async Task IncompleteRequest_IsRejected(string method, string path, string? json)
        => Assert.Equal(HttpStatusCode.BadRequest, await Send(method, path, json));

    [Theory]
    [InlineData("POST", "create", "{}")]
    [InlineData("PUT", "update", "{}")]
    [InlineData("PUT", $"complete/{Id}/{Id}", null)]
    [InlineData("PUT", $"reopen/{Id}/{Id}", null)]
    [InlineData("PUT", "retention", """{"months":1}""")]
    [InlineData("PUT", "consumption", """{"wastePercent":1}""")]
    [InlineData("DELETE", $"delete/{Id}", null)]
    public async Task ForeignWebsite_MayNotChangeAnything(string method, string path, string? json)
        => Assert.Equal(HttpStatusCode.Forbidden, await Send(method, path, json, "http://evil.example"));

    [Fact]
    public async Task ClientCanChangeTheTypesOfFinishingAndSelectThem()
    {
        IJobManager client = CreateClient();
        FinishingList list = new(["Arbeit B", "Ä & <b>"]);
        Job job = CreateJob("4711");
        job = job with { Parts = [job.Parts[0] with { Finishing = list }] };

        Assert.Null(await client.SaveFinishing(list));
        Assert.Equal(JobResult.Done(false), await client.Create(new SaveJobRequest(job, [])));
        Assert.Equal("Ein Eintrag ist doppelt vorhanden.", (await client.SaveFinishing(new FinishingList(["a", "A"])))?.Message);
        Assert.Equal(
            JobResult.Invalid("Ein Eintrag ist doppelt vorhanden."),
            await client.Update(new SaveJobRequest(job with { Version = EntityId.CreateNew(), Parts = [job.Parts[0] with { Finishing = new FinishingList(["a", "a"]) }] }, [job.Version])));
        await client.CompletePart(job.Id, job.Parts[0].Id);

        Assert.Equal(list.Entries, Assert.Single(Assert.Single((await client.GetCompleted(50)).Jobs).Parts).Finishing.Entries);
    }

    [Fact]
    public async Task ClientCanChangeTheSurcharge()
    {
        IJobManager client = CreateClient();

        Assert.Null(await client.SaveConsumption(new ConsumptionSettings(2.5m)));
        Assert.Equal("Der Wert muss zwischen 0 und 100 liegen.", (await client.SaveConsumption(new ConsumptionSettings(100.1m)))?.Message);
        Assert.Equal("Es ist höchstens eine Nachkommastelle erlaubt.", (await client.SaveConsumption(new ConsumptionSettings(2.55m)))?.Message);

        IJobManager server = _factory.Services.GetRequiredService<IJobManager>();
        Assert.Equal(new ConsumptionSettings(2.5m), await server.Consumption.FirstAsync().Timeout(Limit));
    }

    [Theory]
    [InlineData("PUT", "finishing", "{}")]
    [InlineData("PUT", "finishing", """{"entries":null}""")]
    [InlineData("PUT", "finishing", """{"entries":["Arbeit A",null]}""")]
    [InlineData("PUT", "finishing", """{"entries":"Arbeit A"}""")]
    [InlineData("POST", "create", $$$"""{"job":{"id":"{{{Id}}}","version":"{{{Id}}}","name":"x","dueDate":"2027-01-08","urgency":"Rush","parts":[{"id":"{{{Id}}}","label":null,"foilName":"50","foilCategory":"Matt","sides":1,"width":70,"length":100,"sheets":1,"finishing":{"entries":[null]}}]},"basedOn":[]}""")]
    public async Task IncompleteFinishing_IsRejected(string method, string path, string json)
        => Assert.Equal(HttpStatusCode.BadRequest, await Send(method, path, json));

    [Fact]
    public async Task ChangesArriveInEveryBrowser()
    {
        IJobManager client = CreateClient();
        using HttpClient browser = _factory.CreateClient();
        using HttpResponseMessage response = await browser.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken)
                                                          .WaitAsync(Limit, TestContext.Current.CancellationToken);
        using StreamReader reader = new(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));
        Job job = CreateJob("<b>4711</b>");

        await client.Create(new SaveJobRequest(job, []));
        Job received = Assert.Single((await ReadEvent<JobList>(reader, SsEventNames.Jobs)).Open);
        Assert.Equal((job.Id, job.Version, "<b>4711</b>"), (received.Id, received.Version, received.Name));
        await client.CompletePart(job.Id, job.Parts[0].Id);
        Assert.Empty((await ReadEvent<JobList>(reader, SsEventNames.Jobs)).Open);

        await client.SaveRetention(new JobRetention(7));
        Assert.Equal(new JobRetention(7), await ReadEvent<JobRetention>(reader, SsEventNames.JobRetention));

        await client.SaveFinishing(new FinishingList(["Arbeit A"]));
        Assert.Equal(["Arbeit A"], (await ReadEvent<FinishingList>(reader, SsEventNames.JobFinishing)).Entries);

        await client.SaveConsumption(new ConsumptionSettings(2.5m));
        Assert.Equal(new ConsumptionSettings(2.5m), await ReadEvent<ConsumptionSettings>(reader, SsEventNames.JobConsumption));

        await _factory.Services.GetRequiredService<ISpoolPriceManager>().Update(PriceDefinition.New("Matt", 0, 3000));
        Assert.Equal([new RollLength(SpoolCategory.From("Matt"), 3000)], (await ReadEvent<RollLengthList>(reader, SsEventNames.RollLengths)).Entries);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (IAsyncDisposable disposable in _disposables)
        {
            await disposable.DisposeAsync();
        }

        await _factory.DisposeAsync();
    }

    private static Job CreateJob(string name)
        => new(
            EntityId.CreateNew(),
            EntityId.CreateNew(),
            name,
            null,
            new DateOnly(2027, 1, 8),
            JobUrgency.Urgent,
            [new JobPart(EntityId.CreateNew(), "Umschlag", SpoolName.From("50"), SpoolCategory.From("Matt"), 2, 48.7m, 33m, 2500)]);

    private async Task<HttpStatusCode> Send(string method, string path, string? json, string? origin = null)
    {
        using HttpClient client = _factory.CreateClient();
        using HttpRequestMessage request = new(new HttpMethod(method), $"/api/job-manager/{path}")
                                           {
                                               Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json"),
                                           };
        if(origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private static async Task<T> ReadEvent<T>(StreamReader reader, string name)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        JsonSerializerOptions options = new();
        ConfigureClientOptions(options);
        while (await reader.ReadLineAsync(timeout.Token) != $"event: {name}")
        {
        }

        return JsonSerializer.Deserialize((await reader.ReadLineAsync(timeout.Token))!["data: ".Length..], (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T)))!;
    }

    // Uses the real registration, so that the base path of the client is covered as well.
    private IJobManager CreateClient()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.Configure<JsonSerializerOptions>(ConfigureClientOptions);
        ClientCoreConfig.Config(services, _factory.Server.BaseAddress.AbsoluteUri);
        Assert.Contains(services, service => service.ServiceType == typeof(IJobManager) && service.ImplementationType == typeof(JobManagerApi));
        services.AddTransient(provider => new RestApiSettings
                                          {
                                              ContentSerializer = new SystemTextJsonContentSerializer(provider.GetRequiredService<IOptions<JsonSerializerOptions>>().Value),
                                              HttpMessageHandlerFactory = _factory.Server.CreateHandler,
                                          });
        ServiceProvider provider = services.BuildServiceProvider();
        _disposables.Add(provider);
        return new JobManagerApi(null!, provider.GetRequiredService<IJobManagerApi>());
    }

    // Mirrors the client's Program.cs.
    private static void ConfigureClientOptions(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance);
        options.Converters.Add(new VogenTypesFactory());
        options.Converters.Add(new ChangeJsonConverterFactory());
    }

    private class QuietSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod?.Name switch
            {
                $"get_{nameof(ISpoolManager.CurrentSpools)}" => Observable.Never<IChangeSet<ReadySpoolModel, EntityId>>(),
                $"get_{nameof(ISpoolManager.KnowenCategorys)}" => Observable.Never<IChangeSet<SpoolCategory, SpoolCategory>>(),
                $"get_{nameof(ISpoolManager.Count)}" => Observable.Never<SpoolAmount>(),
                _ => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}"),
            };
    }
}
