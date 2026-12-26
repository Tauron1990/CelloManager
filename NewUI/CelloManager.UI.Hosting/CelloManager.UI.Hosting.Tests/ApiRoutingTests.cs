using System.Reflection;
using System.Text.Json;
using CelloManager.Core;
using CelloManager.UI.Hosting.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

public sealed class ApiRoutingTests
{
    [Fact]
    public async Task SpoolManagerExport_ExecutesHandlerAndReturnsJson()
    {
        ISpoolManager manager = DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>();
        ExportingSpoolManager managerProxy = (ExportingSpoolManager)(object)manager;
        await using WebApplicationFactory<global::Program> factory = CreateFactory(manager);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/api/spoolmanager/export", TestContext.Current.CancellationToken);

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
        await using WebApplicationFactory<global::Program> factory = CreateFactory(DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>());
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/api/not-a-route", TestContext.Current.CancellationToken);

        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == System.Net.HttpStatusCode.NotFound, $"{response.StatusCode}: {body}");

        using HttpResponseMessage nestedResponse = await client.GetAsync("/api/spoolmanager/not-a-route", TestContext.Current.CancellationToken);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, nestedResponse.StatusCode);
    }

    [Fact]
    public async Task SpoolManagerExport_HonorsConfiguredPathBase()
    {
        ISpoolManager manager = DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>();
        ExportingSpoolManager managerProxy = (ExportingSpoolManager)(object)manager;
        await using WebApplicationFactory<global::Program> factory = CreateFactory(manager, "/mounted");
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/mounted/api/spoolmanager/export", TestContext.Current.CancellationToken);

        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {body}");
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(managerProxy.ExportWasCalled);
    }

    [Fact]
    public async Task NonApiRoute_UsesSpaFallback()
    {
        await using WebApplicationFactory<global::Program> factory = CreateFactory(DispatchProxy.Create<ISpoolManager, ExportingSpoolManager>());
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/client-route", TestContext.Current.CancellationToken);

        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {body}");
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<base href=\"/\" />", body);
    }

    private static WebApplicationFactory<global::Program> CreateFactory(ISpoolManager manager, string? pathBase = null)
        => new WebApplicationFactory<global::Program>()
           .WithWebHostBuilder(builder =>
           {
               if (pathBase is not null)
               {
                   builder.UseSetting("PathBase", pathBase);
               }

               builder.ConfigureTestServices(services =>
               {
                   services.RemoveAll<ISpoolManager>();
                   services.AddSingleton(manager);
                   services.RemoveAll<EventsApiHelper>();
                   services.AddScoped<EventsApiHelper>();
                   ServiceDescriptor? repositoryStartup = services.FirstOrDefault(service =>
                       service.ServiceType == typeof(IHostedService)
                    && service.ImplementationType == typeof(RepositoryStartUp));
                   if (repositoryStartup is not null)
                   {
                       services.Remove(repositoryStartup);
                   }
               });
           });

    private class ExportingSpoolManager : DispatchProxy
    {
        public bool ExportWasCalled { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name != nameof(ISpoolManager.ExportToJson))
            {
                throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
            }

            ExportWasCalled = true;
            return Task.FromResult<ExportResult>("export-test");
        }
    }
}
