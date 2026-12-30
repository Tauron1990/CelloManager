// ReSharper disable All

using System.Net;
using System.Reactive;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Covers the explorer of the import directories and the transport of import data, both through the client.</summary>
public sealed class ImportFileApiTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("CelloManager.Explorer-").FullName;

    public void Dispose() => Directory.Delete(_directory, true);

    [Fact]
    public async Task ClientBrowsesFromTheOverviewIntoFoldersWithSpecialNames()
    {
        string folder = Directory.CreateDirectory(Path.Combine(_directory, "Größe & Maß #1 + 50%")).FullName;
        File.WriteAllText(Path.Combine(folder, "a.json"), "[]");

        await WithClient(async (services, _) =>
                         {
                             IImportFileManager client = services.GetRequiredService<IImportFileManager>();

                             ImportFolderContent overview = Content(await client.GetContent(null));
                             ImportFolderContent root = Content(await client.GetContent(Assert.Single(overview.Entries).Path));
                             ImportFolderContent content = Content(await client.GetContent(Assert.Single(root.Entries).Path));

                             Assert.Null(overview.Path);
                             Assert.Equal((folder, _directory), (content.Path, content.ParentPath));
                             ImportFileEntry file = Assert.Single(content.Entries);
                             Assert.Equal(("a.json", ImportEntryKind.Json, 2L), (file.Name, file.Kind, file.Size));
                         });
    }

    [Fact]
    public Task UnavailableFolderHasNoContent()
        => WithClient(async (services, _) =>
                      {
                          IImportFileManager client = services.GetRequiredService<IImportFileManager>();

                          Assert.True(await client.GetContent(Path.Combine(_directory, "missing")) is Unit);
                          Assert.True(await client.GetContent(Path.GetTempPath()) is Unit);
                      });

    [Fact]
    public async Task FolderCannotBeRequestedWithAnotherMethod()
    {
        await using IsolatedHostFactory factory = new(DispatchProxy.Create<ISpoolManager, RecordingManager>());
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.PostAsync("/api/import-file-manager/content", null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Theory]
    [InlineData("{\"Spools\":[{\"Name\":\"50 \\\"A\\\"\",\"Category\":\"Größe\"}],\r\n\"Prices\":[]}")]
    [InlineData(@"C:\Import\Größe & Maß.json")]
    public Task ImportedTextReachesTheManagerUnchanged(string data)
        => WithClient(async (services, manager) =>
                      {
                          ISpoolManager client = services.GetRequiredService<ISpoolManager>();

                          Assert.Null(await client.ImportFromJson(data));
                          Assert.Null(await client.ImportFromLegacy(data));

                          Assert.Equal([data, data], manager.Imported);
                      });

    private static ImportFolderContent Content(Maybe<ImportFolderContent> result)
        => result is ImportFolderContent content ? content : throw new InvalidOperationException("The folder is not available.");

    private async Task WithClient(Func<IServiceProvider, RecordingManager, Task> test)
    {
        ISpoolManager manager = DispatchProxy.Create<ISpoolManager, RecordingManager>();
        await using IsolatedHostFactory isolated = new(manager);
        await using WebApplicationFactory<Program> factory = isolated.WithWebHostBuilder(builder => builder.UseSetting("Import:AllowedDirectories:0", _directory));
        ServiceCollection services = new();
        services.AddLogging();
        services.Configure<JsonSerializerOptions>(ConfigureClientOptions);
        ClientCoreConfig.Config(services, factory.Server.BaseAddress.AbsoluteUri);
        services.AddTransient(provider => new RestApiSettings
                                          {
                                              ContentSerializer = new SystemTextJsonContentSerializer(provider.GetRequiredService<IOptions<JsonSerializerOptions>>().Value),
                                              HttpMessageHandlerFactory = factory.Server.CreateHandler,
                                          });
        services.AddSingleton<IEventApi>(_ => null!);
        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        await test(scope.ServiceProvider, (RecordingManager)(object)manager);
    }

    // Mirrors the client's Program.cs.
    private static void ConfigureClientOptions(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance);
        options.Converters.Add(new VogenTypesFactory());
        options.Converters.Add(new ChangeJsonConverterFactory());
    }

    private class RecordingManager : DispatchProxy
    {
        public List<string> Imported { get; } = [];

        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if(targetMethod?.Name is not (nameof(ISpoolManager.ImportFromJson) or nameof(ISpoolManager.ImportFromLegacy)))
            {
                throw new NotSupportedException(targetMethod?.Name);
            }

            Imported.Add((string)args![0]!);
            return Task.FromResult<ErrorMessage?>(null);
        }
    }
}
