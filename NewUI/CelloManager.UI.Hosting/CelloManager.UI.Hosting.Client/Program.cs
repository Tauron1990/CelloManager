using CelloManager.UI.Hosting.Client;
using CelloManager.UI.Hosting.Client.Core;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<Routes>("#app");

UITheming.Register(builder.Services);
ClientCoreConfig.Config(builder.Services, builder.HostEnvironment.BaseAddress);

await builder.Build().RunAsync().ConfigureAwait(false);