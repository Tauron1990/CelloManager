using System.Text.Json.Serialization.Metadata;
using CelloManager.Core;
using CelloManager.UI;
using CelloManager.UI.Hosting;
using CelloManager.UI.Hosting.Components;
using CelloManager.UI.Hosting.Services;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Serialization;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using _Imports = CelloManager.UI.Hosting.Client._Imports;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
       .AddInteractiveServerComponents()
       .AddInteractiveWebAssemblyComponents();
builder.Services.ConfigureHttpJsonOptions(jo =>
                                          {
                                              jo.SerializerOptions.TypeInfoResolver = JsonTypeInfoResolver.Combine(jo.SerializerOptions.TypeInfoResolver, SerializerContext.Instance);
                                              jo.SerializerOptions.Converters.Add(new VogenTypesFactory());
                                              jo.SerializerOptions.Converters.Add(new ChangeJsonConverterFactory());
                                          })
       .AddProblemDetails()
       .AddHealthChecks();

builder.Services.AddBackEndServices();
Logging.ConfigurateLogger(builder.Logging);

WebApplication app = builder.Build();

app.UseForwardedHeaders();


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

StaticWebAssetsLoader.UseStaticWebAssets(app.Environment, app.Configuration);
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.MapStaticAssets();

app.MapGet("/api/Events", (EventsApiHelper eventsApiHelper, CancellationToken ct) => eventsApiHelper.GetServerEvents(ct));

SpoolManagerApi.RegisterEndpoints(app);
SpoolPriceManagerApi.RegisterEndpoints(app);
OrderManagerApi.RegisterEndpoints(app);

app.UseHealthChecks("/health");

app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode()
   .AddInteractiveWebAssemblyRenderMode()
   .AddAdditionalAssemblies(typeof(_Imports).Assembly, typeof(UIMarker).Assembly);

app.Run();