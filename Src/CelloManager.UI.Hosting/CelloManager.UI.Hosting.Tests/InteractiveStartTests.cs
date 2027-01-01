// ReSharper disable All
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using CelloManager.Core;
using CelloManager.UI.Layout;
using CelloManager.UI.ViewModels;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>The first visit runs on the server, later ones in the browser.</summary>
public sealed class InteractiveStartTests
{
    private const string Circuit = "/_blazor?id=unknown";

    [Theory]
    [InlineData("/", null, "/")]
    [InlineData("/cellomanager", null, "/")]
    [InlineData("/options/theme", null, "/")]
    [InlineData("/does/not/exist", null, "/")]
    [InlineData("/mounted/editor", "/mounted", "/mounted/")]
    public async Task EveryPage_StartsInAutoModeWithoutPrerendering(string path, string? pathBase, string expectedBase)
    {
        string html = await GetPage(path, pathBase);

        Assert.Equal(2, Regex.Count(html, "<!--Blazor:\\{\"type\":\"auto\""));
        Assert.DoesNotContain("prerenderId", html);
        Assert.Contains("_framework/blazor.web.js", html);
        Assert.Contains("_content/CelloManager.UI/selectOnFocus.js", html);
        Assert.Contains($"<base href=\"{expectedBase}\" />", html);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    public async Task EveryLinkedFile_IsDelivered(string path)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        string html = await client.GetStringAsync(path, TestContext.Current.CancellationToken);

        foreach (string file in FindFiles(html).Where(file => !file.StartsWith("http", StringComparison.Ordinal)))
        {
            using HttpResponseMessage response = await client.GetAsync($"/{file}", TestContext.Current.CancellationToken);

            // A missing file is answered with the page itself.
            Assert.True(response.IsSuccessStatusCode && response.Content.Headers.ContentType?.MediaType != "text/html", file);
        }
    }

    [Fact]
    public async Task OfflineShell_LoadsTheSameFilesAsThePage()
    {
        string page = await GetPage("/");
        string shell = await GetPage("/index.html");

        string[] files = [.. FindFiles(shell).Where(file => !file.EndsWith("blazor.webassembly.js", StringComparison.Ordinal))];
        Assert.True(files.Length > 5);
        Assert.Empty(files.Except(FindFiles(page)));
        Assert.Contains("celloManagerOfflineShell = true", shell);
        Assert.DoesNotContain("celloManagerOfflineShell", page);
    }

    /// <summary>Otherwise a browser with another language loads no German data and the start fails.</summary>
    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    public async Task EveryPage_StartsInGerman(string path)
    {
        string html = await GetPage(path);

        Assert.Contains("<html lang=\"de\">", html);
        Assert.Contains($"applicationCulture: '{GermanCulture.Name}'", html);
    }

    [Fact]
    public async Task Server_RunsInGerman()
    {
        await GetPage("/");

        Assert.Equal(GermanCulture.Name, CultureInfo.DefaultThreadCurrentCulture?.Name);
        Assert.Equal(GermanCulture.Name, CultureInfo.DefaultThreadCurrentUICulture?.Name);
    }

    [Theory]
    [InlineData("http://localhost:5227", false)]
    [InlineData("http://LOCALHOST:5227", false)]
    [InlineData(null, false)]
    [InlineData("http://localhost:3000", true)]
    [InlineData("https://evil.example", true)]
    [InlineData("null", true)]
    public async Task WebSocketsOfForeignWebsites_AreRejected(string? origin, bool isRejected)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = new(HttpMethod.Get, Circuit);
        request.Headers.Host = "localhost:5227";
        request.Headers.Connection.Add("Upgrade");
        request.Headers.TryAddWithoutValidation("Upgrade", "websocket");
        if(origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(isRejected, response.StatusCode == HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("http://localhost", HttpStatusCode.OK)]
    [InlineData("https://evil.example", HttpStatusCode.Forbidden)]
    public async Task Circuits_AreNegotiatedOnlyWithTheOwnOrigin(string origin, HttpStatusCode expected)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = new(HttpMethod.Post, "/_blazor/negotiate?negotiateVersion=1");
        request.Headers.Add("Origin", origin);

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData(typeof(LayoutData))]
    [InlineData(typeof(ClientMessageLog))]
    [InlineData(typeof(InventoryImportSignal))]
    [InlineData(typeof(ErrorDispatcher))]
    public async Task StateOfAUserInterface_IsNotShared(Type service)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await using AsyncServiceScope first = factory.Services.CreateAsyncScope();
        await using AsyncServiceScope second = factory.Services.CreateAsyncScope();

        object instance = first.ServiceProvider.GetRequiredService(service);

        Assert.Same(instance, first.ServiceProvider.GetRequiredService(service));
        Assert.NotSame(instance, second.ServiceProvider.GetRequiredService(service));
    }

    [Fact]
    public async Task ErrorsOfTheBackEnd_HaveTheirOwnDispatcher()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();

        ErrorDispatcher backEnd = factory.Services.GetRequiredKeyedService<ErrorDispatcher>(BackEndExtensions.ServiceKey);

        Assert.NotSame(backEnd, scope.ServiceProvider.GetRequiredService<ErrorDispatcher>());
    }

    [Fact]
    public async Task EveryViewModel_IsRegisteredPerUserInterface()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        IServiceProviderIsService services = factory.Services.GetRequiredService<IServiceProviderIsService>();
        // The others are created by view models with their data.
        Type[] registered = [.. typeof(ViewModelBase).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(ViewModelBase)) && services.IsService(type))];

        Assert.True(registered.Length >= 15);
        // The root provider refuses scoped services, because they would be shared by all browsers.
        await using WebApplicationFactory<Program> validating = factory.WithWebHostBuilder(builder => builder.UseDefaultServiceProvider(options => options.ValidateScopes = true));
        foreach (Type type in registered)
        {
            Assert.Throws<InvalidOperationException>(() => validating.Services.GetRequiredService(type));
        }
    }

    private static IEnumerable<string> FindFiles(string html)
        => Regex.Matches(html, "(?:src|href)=\"([^\"#]+\\.[^\"]+)\"").Select(match => match.Groups[1].Value);

    private static async Task<string> GetPage(string path, string? pathBase = null)
    {
        await using IsolatedHostFactory factory = CreateFactory(pathBase);
        using HttpClient client = factory.CreateClient();
        return await client.GetStringAsync(path, TestContext.Current.CancellationToken);
    }

    private static IsolatedHostFactory CreateFactory(string? pathBase = null) => new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>(), pathBase);

    private class UnusedSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
    }
}
