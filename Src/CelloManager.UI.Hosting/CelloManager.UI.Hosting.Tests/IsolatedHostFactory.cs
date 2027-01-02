// ReSharper disable All
using CelloManager.Core;
using CelloManager.Core.Logic.Updates;
using CelloManager.UI.Hosting.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using EverTask.Logger;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>
///     Starts the host with databases in a disposable directory. Host tests must use this factory instead of a plain
///     <see cref="WebApplicationFactory{TEntryPoint}" />, which would open the user's production databases.
/// </summary>
internal sealed class IsolatedHostFactory(ISpoolManager manager, string? pathBase = null, IReleaseSource? releases = null) : WebApplicationFactory<Program>
{
    public string DatabaseDirectory { get; } = Directory.CreateTempSubdirectory("CelloManager.Tests-").FullName;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // EverTask receives its storage path during service registration, so ConfigureTestServices would be too late.
        builder.UseSetting("DatabaseDirectory", DatabaseDirectory);
        // Every start creates both databases, and their SQL would be most of the output.
        builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore", "Warning");
        if(pathBase is not null)
        {
            builder.UseSetting("PathBase", pathBase);
        }

        builder.ConfigureTestServices(ReplaceServices);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        // Pooled connections keep the database files locked on Windows.
        SqliteConnection.ClearAllPools();
        if(Directory.Exists(DatabaseDirectory))
        {
            Directory.Delete(DatabaseDirectory, true);
        }
    }

    private void ReplaceServices(IServiceCollection services)
    {
        services.RemoveAll<ISpoolManager>();
        services.AddSingleton(manager);
        // Tests must never send requests to GitHub.
        services.RemoveAll<IReleaseSource>();
        services.AddSingleton(releases ?? new FakeReleaseSource());
        services.RemoveAll(typeof(IEverTaskLogger<>));
        services.AddSingleton(typeof(IEverTaskLogger<>), typeof(QuietEverTaskLogger<>));
        services.RemoveAll<EventsApiHelper>();
        services.AddScoped<EventsApiHelper>();
        ServiceDescriptor? repositoryStartup = services.FirstOrDefault(service =>
                                                                           service.ServiceType == typeof(IHostedService)
                                                                        && service.ImplementationType == typeof(RepositoryStartUp));
        if(repositoryStartup is not null)
        {
            services.Remove(repositoryStartup);
        }
    }
}