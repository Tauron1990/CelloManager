using System.Runtime.InteropServices.JavaScript;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CelloManager.UI;
using CelloManager.UI.Hosting.Client;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Serialization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

GermanCulture.UseEverywhere();

WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);

// The page of the server names its components itself; only the offline shell in index.html has a place for them.
if(OperatingSystem.IsBrowser() && JSHost.GlobalThis.GetPropertyAsBoolean("celloManagerOfflineShell"))
{
    builder.RootComponents.Add<Routes>("#app");
    builder.RootComponents.Add<HeadOutlet>("head::after");
}

builder.Services.Configure<JsonSerializerOptions>(jo =>
                                                  {
                                                      jo.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                                                      jo.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
                                                      jo.TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance);
                                                      jo.Converters.Add(new VogenTypesFactory());
                                                      jo.Converters.Add(new ChangeJsonConverterFactory());
                                                  });

UITheming.Register(builder.Services);
ClientCoreConfig.Config(builder.Services, builder.HostEnvironment.BaseAddress);
CelloManagerUI.Register(builder.Services);

await builder.Build().RunAsync().ConfigureAwait(false);