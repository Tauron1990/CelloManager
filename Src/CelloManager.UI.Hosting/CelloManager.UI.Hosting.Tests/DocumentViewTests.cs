// ReSharper disable All

using System.Net;
using System.Reflection;
using System.Text;
using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>The addresses that a browser opens in a tab: a PDF, or a page that explains why there is none.</summary>
public sealed class DocumentViewTests
{
    private const string View = "/api/document-manager/view";
    private const string NoFoils = "Es gibt keine Folien.";
    private const string NoOrders = "Es gibt keine offenen Bestellungen.";
    private const string OrderClosed = "Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.";
    private const string NotCreated = "Das PDF konnte nicht erstellt werden. Laden Sie die Seite neu, um es noch einmal zu versuchen.";

    private static readonly SpoolData Spool = SpoolData.New("50", "Matt", 2, 5);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null)]
    [InlineData("/cello")]
    public async Task BrowserShowsThePdfAndKnowsItsName(string? pathBase)
    {
        await using HttpsHost host = HttpsHost.StartInMemory(pathBase: pathBase);
        PendingOrder order = await AddData(host);

        await AssertPdf(host, $"{pathBase}{View}/stock-list", "Folienbestand-");
        await AssertPdf(host, $"{pathBase}{View}/count-list", "Inventurliste-");
        await AssertPdf(host, $"{pathBase}{View}/orders", "Bestellungen-");
        await AssertPdf(host, $"{pathBase}{View}/order/{order.Id}", $"Bestellung-{order.Time.ToLocalTime():yyyy-MM-dd-HHmm}.pdf");
    }

    [Theory]
    [InlineData("stock-list", NoFoils)]
    [InlineData("count-list", NoFoils)]
    [InlineData("orders", NoOrders)]
    [InlineData("order/3b0b9b0e-52a5-4d5b-9b8a-0c7f6f1a2d11", OrderClosed)]
    public async Task MissingDataIsExplainedOnAPage(string path, string reason)
    {
        await using HttpsHost host = HttpsHost.StartInMemory();

        await AssertPage(host.CreateClient(), $"{View}/{path}", HttpStatusCode.NotFound, reason);
    }

    [Fact]
    public async Task ReloadingShowsTheCurrentState()
    {
        await using HttpsHost host = HttpsHost.StartInMemory();
        PendingOrder order = await AddData(host);
        string address = $"{View}/order/{order.Id}";
        await AssertPdf(host, address, "Bestellung-");
        int before = (await Load(host, $"{View}/stock-list")).Length;

        SpoolRepository repository = host.Services.GetRequiredService<SpoolRepository>();
        Assert.True(await repository.CompleteOrder(order, true));
        foreach (int number in Enumerable.Range(1, 100)) await repository.UpdateSpool(SpoolData.New($"{number} neu", "Glanz", 1, 1));

        await AssertPage(host.CreateClient(), address, HttpStatusCode.NotFound, OrderClosed);
        Assert.True((await Load(host, $"{View}/stock-list")).Length > before);
    }

    [Theory]
    [InlineData("stock-list")]
    [InlineData("count-list")]
    [InlineData("orders")]
    [InlineData("order/3b0b9b0e-52a5-4d5b-9b8a-0c7f6f1a2d11")]
    public async Task FailureIsExplainedWithoutInternalDetails(string path)
    {
        await using IsolatedHostFactory isolated = new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>());
        await using WebApplicationFactory<Program> factory = Use(isolated, () => throw new InvalidOperationException(@"Geheim in C:\Daten"));

        string page = await AssertPage(factory.CreateClient(), $"{View}/{path}", HttpStatusCode.InternalServerError, NotCreated);

        Assert.DoesNotContain("Geheim", page, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReasonIsShownAsTextOnly()
    {
        const string Reason = "Größe <b>5</b> & \"mehr\"";
        await using IsolatedHostFactory isolated = new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>());
        await using WebApplicationFactory<Program> factory = Use(isolated, () => new ErrorMessage("PDF", Reason));

        string page = await AssertPage(factory.CreateClient(), $"{View}/orders", HttpStatusCode.NotFound, Reason);

        Assert.DoesNotContain("<b>", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnusualFileNameIsTransferredSafely()
    {
        const string Name = "Übersicht \"größer\"; x=1.pdf";
        await using IsolatedHostFactory isolated = new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>());
        await using WebApplicationFactory<Program> factory = Use(isolated, () => new PdfFile(Name, "%PDF-1.7"u8.ToArray()));
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync($"{View}/orders", Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(("inline", Name), (response.Content.Headers.ContentDisposition?.DispositionType, response.Content.Headers.ContentDisposition?.FileNameStar));
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("DELETE")]
    public async Task AddressesCanOnlyBeRead(string method)
    {
        await using HttpsHost host = HttpsHost.StartInMemory();
        await AddData(host);
        using HttpClient client = host.CreateClient();
        using HttpRequestMessage request = new(new HttpMethod(method), $"{View}/stock-list");

        using HttpResponseMessage response = await client.SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task ClosedHttpShowsTheNewAddressInsteadOfThePdf()
    {
        await using HttpsHost host = HttpsHost.StartInMemory(settings: [("Https:Enabled", "true"), ("Https:AllowHttp", "false")]);
        host.Connection.Local = FakeConnectionFilter.Server;
        host.Connection.Remote = HttpsHost.OtherComputer;
        await AddData(host);
        using HttpClient client = host.CreateClient();
        using HttpRequestMessage request = new(HttpMethod.Get, $"{View}/stock-list");
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,*/*;q=0.8");

        using HttpResponseMessage response = await client.SendAsync(request, Token);

        Assert.Equal((HttpStatusCode.Forbidden, "text/html"), (response.StatusCode, response.Content.Headers.ContentType?.MediaType));
        Assert.Contains("nur noch verschlüsselt erreichbar", await response.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
    }

    private static async Task<PendingOrder> AddData(HttpsHost host)
    {
        SpoolRepository repository = host.Services.GetRequiredService<SpoolRepository>();
        PendingOrder order = PendingOrder.New([Spool], spool => spool.NeedAmount);
        await repository.UpdateSpool(Spool);
        await repository.AddOrder(order);
        return order;
    }

    private static async Task<byte[]> Load(HttpsHost host, string address)
    {
        using HttpClient client = host.CreateClient();
        using HttpResponseMessage response = await client.GetAsync(address, Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsByteArrayAsync(Token);
    }

    private static async Task AssertPdf(HttpsHost host, string address, string name)
    {
        using HttpClient client = host.CreateClient();
        using HttpResponseMessage response = await client.GetAsync(address, Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("inline", response.Content.Headers.ContentDisposition?.DispositionType);
        string fileName = response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? string.Empty;
        Assert.StartsWith(name, fileName, StringComparison.Ordinal);
        Assert.Matches(@"^\w+-\d{4}-\d\d-\d\d(-\d{4})?\.pdf$", fileName);
        Assert.StartsWith("%PDF-", Encoding.Latin1.GetString(await response.Content.ReadAsByteArrayAsync(Token)), StringComparison.Ordinal);
    }

    private static async Task<string> AssertPage(HttpClient client, string address, HttpStatusCode status, string text)
    {
        using HttpResponseMessage response = await client.GetAsync(address, Token);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(("text/html", "utf-8"), (response.Content.Headers.ContentType?.MediaType, response.Content.Headers.ContentType?.CharSet));
        Assert.True(response.Headers.CacheControl?.NoStore);
        string page = await response.Content.ReadAsStringAsync(Token);
        Assert.Contains("lang=\"de\"", page, StringComparison.Ordinal);
        Assert.Contains(text, WebUtility.HtmlDecode(page), StringComparison.Ordinal);
        return page;
    }

    private static WebApplicationFactory<Program> Use(IsolatedHostFactory factory, Func<PdfFileResult> create)
        => factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                                                                               {
                                                                                   services.RemoveAll<IDocumentManager>();
                                                                                   services.AddSingleton<IDocumentManager>(new FakeDocuments(create));
                                                                               }));

    private sealed class FakeDocuments(Func<PdfFileResult> create) : IDocumentManager
    {
        public async Task<PdfFileResult> CreateStockList() => create();

        public async Task<PdfFileResult> CreateCountList() => create();

        // Fails before a task exists.
        public Task<PdfFileResult> CreateOrder(EntityId orderId) => Task.FromResult(create());

        public async Task<PdfFileResult> CreateOrders() => create();
    }

    private class UnusedSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
    }
}
