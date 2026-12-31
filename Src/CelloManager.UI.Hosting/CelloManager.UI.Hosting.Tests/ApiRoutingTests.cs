// ReSharper disable All
using System.Net;
using System.Reflection;
using System.Text.Json;
using CelloManager.Core.Logic.Foil;
using CelloManager.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

// ReSharper disable SuspiciousTypeConversion.Global

namespace CelloManager.UI.Hosting.Tests;

public sealed class ApiRoutingTests
{
    [Fact]
    public async Task SpoolManagerExport_ExecutesHandlerAndReturnsJson()
    {
        ISpoolManager manager = DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>();
        ExportingSpoolManager managerProxy = (ExportingSpoolManager)manager;
        await using IsolatedHostFactory factory = CreateFactory(manager);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/api/spool-manager/export", TestContext.Current.CancellationToken);

        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {body}");
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using JsonDocument json = JsonDocument.Parse(body);
        Assert.Contains("export-test", json.RootElement.ToString());
        Assert.True(managerProxy.ExportWasCalled);
    }

    [Fact]
    public async Task UnknownApiRoute_ReturnsNotFound()
    {
        await using IsolatedHostFactory factory = CreateFactory(DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>());
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/api/not-a-route", TestContext.Current.CancellationToken);

        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{response.StatusCode}: {body}");

        using HttpResponseMessage nestedResponse = await client.GetAsync("/api/spool-manager/not-a-route", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, nestedResponse.StatusCode);
    }

    [Fact]
    public async Task SpoolManagerExport_HonorsConfiguredPathBase()
    {
        ISpoolManager manager = DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>();
        ExportingSpoolManager managerProxy = (ExportingSpoolManager)manager;
        await using IsolatedHostFactory factory = CreateFactory(manager, "/mounted");
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/mounted/api/spool-manager/export", TestContext.Current.CancellationToken);

        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {body}");
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(managerProxy.ExportWasCalled);
    }

    [Fact]
    public async Task NonApiRoute_UsesSpaFallback()
    {
        await using IsolatedHostFactory factory = CreateFactory(DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>());
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/client-route", TestContext.Current.CancellationToken);

        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {body}");
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<base href=\"/\" />", body);
    }

    [Fact]
    public async Task ConfiguredPathBase_ServesStaticFilesAndRejectsUnknownApiRoutes()
    {
        await using IsolatedHostFactory factory = CreateFactory(DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>(), "/mounted");
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage asset = await client.GetAsync("/mounted/manifest.webmanifest", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, asset.StatusCode);
        Assert.NotEqual("text/html", asset.Content.Headers.ContentType?.MediaType);

        using HttpResponseMessage unknownApi = await client.GetAsync("/mounted/api/not-a-route", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, unknownApi.StatusCode);
    }

    [Fact]
    public async Task ConfiguredPathBase_DeepLinkUsesMatchingBaseElement()
    {
        await using IsolatedHostFactory factory = CreateFactory(DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>(), "/mounted");
        using HttpClient client = factory.CreateClient();

        string html = await client.GetStringAsync("/mounted/section/page", TestContext.Current.CancellationToken);

        Assert.Contains("<base href=\"/mounted/\" />", html);
        Assert.DoesNotContain("<!--<base", html);
    }

    [Fact]
    public async Task Host_UsesOnlyDisposableDatabases()
    {
        IsolatedHostFactory factory = CreateFactory(DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>());
        await using (factory)
        {
            using HttpClient client = factory.CreateClient();
            using IServiceScope scope = factory.Services.CreateScope();
            string? connectionString = scope.ServiceProvider.GetRequiredService<SpoolDataBase>().Database.GetConnectionString();

            Assert.Equal(
                Path.Combine(factory.DatabaseDirectory, "spools.db"),
                new SqliteConnectionStringBuilder(connectionString).DataSource);
            Assert.True(File.Exists(Path.Combine(factory.DatabaseDirectory, "tasks.db")));
        }

        Assert.False(Directory.Exists(factory.DatabaseDirectory));
    }

    [Fact]
    public async Task ImportDirectories_AreReadFromConfiguration()
    {
        await using IsolatedHostFactory factory = CreateFactory(DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>());
        string first = Path.Combine(factory.DatabaseDirectory, "first");
        string second = Path.Combine(factory.DatabaseDirectory, "second");
        await using WebApplicationFactory<Program> configured = factory.WithWebHostBuilder(builder =>
                                                                                           {
                                                                                               builder.UseSetting("Import:AllowedDirectories:0", first);
                                                                                               builder.UseSetting("Import:AllowedDirectories:1", second);
                                                                                           });

        Assert.Equal([first, second], configured.Services.GetRequiredService<ImportFileResolver>().AllowedDirectories);
    }

    private static IsolatedHostFactory CreateFactory(ISpoolManager manager, string? pathBase = null) => new(manager, pathBase);

    private class ExportingSpoolManager : DispatchProxy
    {
        public bool ExportWasCalled { get; private set; }

        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if(targetMethod?.Name != nameof(ISpoolManager.ExportToJson))
            {
                throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
            }

            ExportWasCalled = true;
            return Task.FromResult<ExportResult>("export-test");
        }
    }
}