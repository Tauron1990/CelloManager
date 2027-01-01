// ReSharper disable All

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
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using ColloManager.Services.Serialization;
using DynamicData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Runs the registered client proxy for the mail templates against the real endpoints.</summary>
public sealed class MailTemplateApiTests
{
    private const string Id = "810843a9-a195-45eb-859d-2def0b8b059d";
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(8);

    private static readonly MailTemplate Template = new(
        EntityId.From(Guid.Parse(Id)),
        "Büro",
        "a@example.com",
        "Bestellung {{ stelle }}",
        [new MailField("Kostenstelle", "stelle", MailFieldKind.Text, true, "4711", [])],
        [new MailField("Menge", "menge", MailFieldKind.Number, true, "1", []), new MailField("Farbe", "farbe", MailFieldKind.Choice, true, "", ["Rot", "Grün"])],
        "{{ menge }} {{ farbe }}",
        "{{ positionen }}");

    private static readonly MailInput Input = new(
        [new MailValue("stelle", MailFieldKind.Text, "K1")],
        [new MailPosition([new MailValue("menge", MailFieldKind.Number, "2.5"), new MailValue("farbe", MailFieldKind.Choice, "Grün")])]);

    [Fact]
    public async Task TemplateIsSavedUsedAndDeleted()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await using ServiceProvider services = CreateClient(factory);
        IMailTemplateManager templates = CreateTemplates(services);

        Assert.Null(await templates.Save(Template));
        OrderMail mail = Assert.IsType<OrderMail>((await templates.CreateMail(Template.Id, Input)).Value);

        Assert.Equal(("a@example.com", "Bestellung K1", "2,5 Grün"), (mail.Recipient, mail.Subject, mail.Body));
        Assert.Equal("mailto:a@example.com?subject=Bestellung%20K1&body=2%2C5%20Gr%C3%BCn", mail.Link);
        Assert.True(await templates.Delete(Template.Id));
        Assert.False(await templates.Delete(Template.Id));
        Assert.Contains("gelöscht", Assert.IsType<ErrorMessage>((await templates.CreateMail(Template.Id, Input)).Value).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PreviewReachesTheClientWithoutBeingStored()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await using ServiceProvider services = CreateClient(factory);

        MailPreview preview = Assert.IsType<MailPreview>((await CreateTemplates(services).Preview(Template)).Value);

        Assert.Equal(new MailPreview("Bestellung 4711", "1 Rot\n1 Rot"), preview);
        Assert.Empty((await factory.Services.GetRequiredService<IMailTemplateManager>().Templates.FirstAsync()).Templates);
    }

    [Fact]
    public async Task RejectionReachesTheClientWithItsReason()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await using ServiceProvider services = CreateClient(factory);
        IMailTemplateManager templates = CreateTemplates(services);
        MailTemplate invalid = Template with { Text = "{{ positionen }}{{ unbekannt }}" };

        ErrorMessage? saved = await templates.Save(invalid);
        ErrorMessage previewed = Assert.IsType<ErrorMessage>((await templates.Preview(invalid)).Value);

        Assert.Contains("Text, Zeile 1", saved?.Message, StringComparison.Ordinal);
        Assert.Contains("unbekannt", saved?.Message, StringComparison.Ordinal);
        Assert.Equal(saved?.Message, previewed.Message);
    }

    [Fact]
    public async Task ChangesArriveInEveryBrowser()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken)
                                                         .WaitAsync(Limit, TestContext.Current.CancellationToken);
        using StreamReader reader = new(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));
        MailTemplateList first = await Next(reader);
        Assert.True(first.IsReadable);
        Assert.Empty(first.Templates);
        await using ServiceProvider services = CreateClient(factory);

        Assert.Null(await CreateTemplates(services).Save(Template));
        Assert.Equal(Template, Assert.Single((await Next(reader)).Templates));
        Assert.True(await CreateTemplates(services).Delete(Template.Id));
        Assert.Empty((await Next(reader)).Templates);
    }

    [Theory]
    [InlineData("PUT", "save", "{}")]
    [InlineData("PUT", "save", """{"id":"810843a9-a195-45eb-859d-2def0b8b059d","name":"x","recipient":"","subject":"x","fields":[],"positionFields":[],"positionLine":""}""")]
    [InlineData("PUT", "save", """{"name":"x","recipient":"","subject":"x","fields":[],"positionFields":[],"positionLine":"","text":"x"}""")]
    [InlineData("PUT", "save", """{"id":"810843a9-a195-45eb-859d-2def0b8b059d","name":"x","recipient":"","subject":"x","fields":[null],"positionFields":[],"positionLine":"","text":"x"}""")]
    [InlineData("PUT", "save", """{"id":"810843a9-a195-45eb-859d-2def0b8b059d","name":"x","recipient":"","subject":"x","fields":[{"label":"x","placeholder":"x","kind":"Unknown","isRequired":false,"defaultValue":"","options":[]}],"positionFields":[],"positionLine":"","text":"x"}""")]
    [InlineData("POST", "preview", "{}")]
    [InlineData("POST", "create", "{}")]
    [InlineData("POST", "create", """{"input":{"values":[],"positions":[]}}""")]
    [InlineData("POST", "create", """{"templateId":"810843a9-a195-45eb-859d-2def0b8b059d"}""")]
    [InlineData("POST", "create", """{"templateId":"810843a9-a195-45eb-859d-2def0b8b059d","input":{"values":[]}}""")]
    [InlineData("POST", "create", """{"templateId":"810843a9-a195-45eb-859d-2def0b8b059d","input":{"values":[null],"positions":[]}}""")]
    [InlineData("POST", "create", """{"templateId":"810843a9-a195-45eb-859d-2def0b8b059d","input":{"values":[{"placeholder":"x","kind":"Text"}],"positions":[]}}""")]
    [InlineData("POST", "create", """{"templateId":"810843a9-a195-45eb-859d-2def0b8b059d","input":{"values":[],"positions":[null]}}""")]
    [InlineData("POST", "create", """{"templateId":"810843a9-a195-45eb-859d-2def0b8b059d","input":{"values":[],"positions":[{}]}}""")]
    public async Task IncompleteRequestsAreRejected(string method, string route, string json)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = new(new HttpMethod(method), $"/api/mail-template-manager/{route}") { Content = new StringContent(json, Encoding.UTF8, "application/json") };

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<MailTemplateList> Next(StreamReader reader)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        while (await reader.ReadLineAsync(timeout.Token) != $"event: {SsEventNames.MailTemplates}")
        {
        }

        string data = (await reader.ReadLineAsync(timeout.Token))!["data: ".Length..];
        JsonSerializerOptions options = new();
        ConfigureClientOptions(options);
        return JsonSerializer.Deserialize(data, (JsonTypeInfo<MailTemplateList>)options.GetTypeInfo(typeof(MailTemplateList)))!;
    }

    private static IMailTemplateManager CreateTemplates(ServiceProvider client) => new MailTemplateManagerApi(null!, client.GetRequiredService<IMailTemplateManagerApi>());

    // Uses the real registration, so that the base path of the client is covered as well.
    private static ServiceProvider CreateClient(IsolatedHostFactory factory)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.Configure<JsonSerializerOptions>(ConfigureClientOptions);
        ClientCoreConfig.Config(services, factory.Server.BaseAddress.AbsoluteUri);
        Assert.Contains(services, service => service.ServiceType == typeof(IMailTemplateManager) && service.ImplementationType == typeof(MailTemplateManagerApi));
        services.AddTransient(provider => new RestApiSettings
                                          {
                                              ContentSerializer = new SystemTextJsonContentSerializer(provider.GetRequiredService<IOptions<JsonSerializerOptions>>().Value),
                                              HttpMessageHandlerFactory = factory.Server.CreateHandler,
                                          });
        return services.BuildServiceProvider();
    }

    // Mirrors the client's Program.cs.
    private static void ConfigureClientOptions(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance);
        options.Converters.Add(new VogenTypesFactory());
        options.Converters.Add(new ChangeJsonConverterFactory());
    }

    private static IsolatedHostFactory CreateFactory() => new(DispatchProxy.Create<ISpoolManager, SilentSpoolManager>());

    private class SilentSpoolManager : DispatchProxy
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
