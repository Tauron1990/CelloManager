using System.Text.Json.Serialization.Metadata;
using CelloManager.Core;
using CelloManager.UI.Hosting;
using CelloManager.UI.Hosting.Services;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Serialization;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(jo =>
                                          {
                                              jo.SerializerOptions.TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance, jo.SerializerOptions.TypeInfoResolver);
                                              jo.SerializerOptions.Converters.Add(new VogenTypesFactory());
                                              jo.SerializerOptions.Converters.Add(new ChangeJsonConverterFactory());
                                          })
       .AddProblemDetails()
       .AddHealthChecks();

builder.Services.AddBackEndServices(
    builder.Configuration["DatabaseDirectory"],
    builder.Configuration.GetSection("Import:AllowedDirectories").Get<string[]>());
builder.Services.AddSingleton<EventsApiHelper>();
builder.Services.AddSingleton(new TrustedHosts(builder.Configuration.GetSection("TrustedHosts").Get<string[]>()));

Logging.ConfigurateLogger(builder.Logging);

WebApplication app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<CrossSiteProtectionMiddleware>();

string? pathBase = builder.Configuration["PathBase"]?.TrimEnd('/');

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
}

if (!string.IsNullOrWhiteSpace(pathBase))
{
    app.UsePathBase(pathBase);
}

// Without this explicit call, routing runs first in the pipeline and matches paths that still contain the path base.
app.UseRouting();

StaticWebAssetsLoader.UseStaticWebAssets(app.Environment, app.Configuration);
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.MapGet("/api/Events", ([FromServices]EventsApiHelper eventsApiHelper, CancellationToken ct) => eventsApiHelper.GetServerEvents(ct));

SpoolManagerApi.RegisterEndpoints(app);
SpoolPriceManagerApi.RegisterEndpoints(app);
OrderManagerApi.RegisterEndpoints(app);

app.UseHealthChecks("/health");

app.Use(async (context, next) =>
                {
                    if (context.GetEndpoint() is not null)
                    {
                        await next(context).ConfigureAwait(false);
                        return;
                    }

                    if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
                     || context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        return;
                    }

                    if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
                    {
                        context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
                        context.Response.Headers.Append("Allow", "GET, HEAD");
                        return;
                    }

                    IFileInfo indexFile = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
                    if (!indexFile.Exists)
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        return;
                    }

                    Stream stream = indexFile.CreateReadStream();
                    await using (stream.ConfigureAwait(false))
                    {
                        using StreamReader reader = new(stream);
                        string html = await reader.ReadToEndAsync(context.RequestAborted).ConfigureAwait(false);
                        string baseHref = context.Request.PathBase.HasValue ? $"{context.Request.PathBase.Value!.TrimEnd('/')}/" : "/";
                        html = html.Replace("<base href=\"/\" />", $"<base href=\"{baseHref}\" />", StringComparison.Ordinal);

                        context.Response.ContentType = "text/html; charset=utf-8";
                        await context.Response.WriteAsync(html, context.RequestAborted).ConfigureAwait(false);
                    }
                });

await app.RunAsync().ConfigureAwait(false);
