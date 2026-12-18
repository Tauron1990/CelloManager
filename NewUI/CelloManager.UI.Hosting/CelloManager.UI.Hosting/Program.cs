using CelloManager.Core;
using CelloManager.UI;
using CelloManager.UI.Hosting;
using CelloManager.UI.Hosting.Components;
using CelloManager.UI.Hosting.Services;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using _Imports = CelloManager.UI.Hosting.Client._Imports;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
       .AddInteractiveServerComponents()
       .AddInteractiveWebAssemblyComponents();

builder.Services.AddBackEndServices();
Logging.ConfigurateLogger(builder.Logging);

WebApplication app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

StaticWebAssetsLoader.UseStaticWebAssets(app.Environment, app.Configuration);
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.MapStaticAssets();

SpoolManagerApi.RegisterEndpoints(app);

app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode()
   .AddInteractiveWebAssemblyRenderMode()
   .AddAdditionalAssemblies(typeof(_Imports).Assembly, typeof(UIMarker).Assembly);

app.Run();