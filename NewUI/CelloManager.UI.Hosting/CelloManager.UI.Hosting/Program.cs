using System.Text.Json.Serialization.Metadata;
using CelloManager.Core;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Updates;
using CelloManager.UI.Hosting;
using CelloManager.UI.Hosting.Services;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Serialization;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;

Installation? installation = Installation.Detect(AppContext.BaseDirectory, Environment.GetEnvironmentVariable(Installation.StartScriptVariable));

// The working directory is the folder of the start script, but the web files belong to the version.
WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = installation?.GetVersionDirectory(installation.Version) });
if(installation is not null)
{
    UpdateStart.AddInstallationSettings(builder.Configuration, installation);
}

// Must come before the services: registering them already uses the database folder.
StartMode mode = UpdateStartup.Decide(installation, installation is null ? null : new InstallationStateFile(installation.RootDirectory).Read(), Environment.GetEnvironmentVariable(Installation.FirstStartVariable));
if(await UpdateStart.Run(mode, installation, builder.Configuration["DatabaseDirectory"], args).ConfigureAwait(false) is { } exitCode)
{
    return exitCode;
}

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
UpdateModule.Config(
    builder.Services,
    typeof(Program).Assembly.GetName().Version!,
    installation,
    mode == StartMode.FirstStart,
    DataModule.GetDirectory(builder.Configuration["DatabaseDirectory"]));
builder.Services.AddSingleton<EventsApiHelper>();
builder.Services.AddSingleton(new TrustedHosts(builder.Configuration.GetSection("TrustedHosts").Get<string[]>()));

Logging.ConfigurateLogger(builder.Logging, installation?.LogDirectory ?? "Log");

WebApplication app = builder.Build();
ServerRestart restart = app.Services.GetRequiredService<ServerRestart>();
InstallationStartUp startUp = app.Services.GetRequiredService<InstallationStartUp>();

app.UseForwardedHeaders();
app.UseMiddleware<CrossSiteProtectionMiddleware>();

// Data accepted before the first start is confirmed would be lost by the way back to the previous version.
app.Use((context, next) =>
        {
            if(startUp.IsReady) return next(context);

            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return Task.CompletedTask;
        });

string? pathBase = builder.Configuration["PathBase"]?.TrimEnd('/');

// Configure the HTTP request pipeline.
if(!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
}

if(!string.IsNullOrWhiteSpace(pathBase))
{
    app.UsePathBase(pathBase);
}

// Without this explicit call, routing runs first in the pipeline and matches paths that still contain the path base.
app.UseRouting();

StaticWebAssetsLoader.UseStaticWebAssets(app.Environment, app.Configuration);
app.UseBlazorFrameworkFiles();

// Without this header a browser may combine files of two versions after an update.
app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache" });

app.MapGet("/api/Events", ([FromServices] EventsApiHelper eventsApiHelper, CancellationToken ct) => eventsApiHelper.GetServerEvents(ct));

SpoolManagerApi.RegisterEndpoints(app);
SpoolPriceManagerApi.RegisterEndpoints(app);
OrderManagerApi.RegisterEndpoints(app);
OrderMailManagerApi.RegisterEndpoints(app);
ImportFileManagerApi.RegisterEndpoints(app);
UpdateManagerApi.RegisterEndpoints(app);

app.UseHealthChecks("/health");

app.Use(async (context, next) =>
        {
            if(context.GetEndpoint() is not null)
            {
                await next(context).ConfigureAwait(false);
                return;
            }

            if(context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            if(!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
            {
                context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
                context.Response.Headers.Append("Allow", "GET, HEAD");
                return;
            }

            IFileInfo indexFile = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
            if(!indexFile.Exists)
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

                context.Response.Headers.CacheControl = "no-cache";
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.WriteAsync(html, context.RequestAborted).ConfigureAwait(false);
            }
        });

await app.RunAsync().ConfigureAwait(false);

return restart.IsRequested ? UpdateStartup.RestartExitCode : 0;