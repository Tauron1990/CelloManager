// ReSharper disable All

using System.Net;
using CelloManager.UI.Hosting.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>The in-memory test server has no addresses; this filter sets those of the connection before anything else runs.</summary>
internal sealed class FakeConnectionFilter : IStartupFilter
{
    public static readonly IPAddress Server = IPAddress.Parse("192.168.1.10");

    public IPAddress? Remote { get; set; } = IPAddress.Loopback;

    public IPAddress? Local { get; set; } = IPAddress.Loopback;

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        => app =>
           {
               app.Use((context, following) =>
                       {
                           context.Connection.RemoteIpAddress = Remote;
                           context.Connection.LocalIpAddress = Local;
                           return following(context);
                       });
               next(app);
           };

    /// <summary>The tests themselves may run in a container.</summary>
    public WebApplicationFactory<Program> Apply(IsolatedHostFactory factory, bool isContainer = false)
        => factory.WithWebHostBuilder(
            builder => builder.ConfigureTestServices(
                services =>
                {
                    // Before the filters of the framework, which may already use the addresses.
                    services.Insert(0, ServiceDescriptor.Singleton<IStartupFilter>(this));
                    services.RemoveAll<ContainerEnvironment>();
                    services.AddSingleton(new ContainerEnvironment(isContainer));
                }));
}
