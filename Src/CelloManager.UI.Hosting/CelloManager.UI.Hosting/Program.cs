using System.Text.Json.Serialization.Metadata;
using CelloManager.Core;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Feedback;
using CelloManager.Core.Logic.Https;
using CelloManager.Core.Logic.Updates;
using CelloManager.UI.Hosting;
using CelloManager.UI.Hosting.Services;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Serialization;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using Microsoft.AspNetCore.Mvc;

GermanCulture.UseEverywhere();

using StopSignals signals = new();

Installation? installation = Installation.Detect(AppContext.BaseDirectory, Environment.GetEnvironmentVariable(Installation.StartScriptVariable));

// The working directory is the folder of the start script, but the web files belong to the version.
WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = installation?.GetVersionDirectory(installation.Version) });
if(installation is not null)
{
    UpdateStart.AddInstallationSettings(builder.Configuration, installation);
}

// Must come before the services: registering them already uses the database folder.
StartMode mode = UpdateStartup.Decide(installation, installation is null ? null : new InstallationStateFile(installation.RootDirectory).Read(), Environment.GetEnvironmentVariable(Installation.FirstStartVariable));
if(await UpdateStart.Run(mode, installation, builder.Configuration["DatabaseDirectory"], args, signals.Token).ConfigureAwait(false) is { } exitCode)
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
    DataModule.GetDirectory(builder.Configuration["DatabaseDirectory"]),
    builder.Configuration.GetValue("Update:Enabled", true));

builder.Services.AddClientApplication();
builder.Services.AddSingleton<EventsApiHelper>();
builder.Services.AddSingleton(ContainerEnvironment.Detect());
builder.Services.AddScoped<FeedbackAccessSource>();
builder.Services.AddScoped<IFeedbackAccessSource>(provider => provider.GetRequiredService<FeedbackAccessSource>());
TrustedHosts trustedHosts = new(builder.Configuration.GetSection("TrustedHosts").Get<string[]>());
builder.Services.AddSingleton(trustedHosts);

// An invalid value prevents the start, so that nobody believes by mistake that HTTPS is turned on.
HttpsStart https = HttpsStart.Read(builder.Configuration, DataModule.GetDirectory(builder.Configuration["DatabaseDirectory"]));
HttpsModule.Config(builder.Services, https, new HttpsEnvironment([.. trustedHosts.Names], PrivateNetworks.GetOwnAddresses, HttpsEndpoint.GetPorts(builder.Configuration), installation is { StartScript: > 0 }));
string? portProblem = https is { Settings.IsEnabled: true, Problem: null } ? HttpsEndpoint.Add(builder, https.Settings.Port) : null;

Logging.ConfigurateLogger(builder.Logging, installation?.LogDirectory ?? "Log");

WebApplication app = builder.Build();
ServerRestart restart = app.Services.GetRequiredService<ServerRestart>();
InstallationStartUp startUp = app.Services.GetRequiredService<InstallationStartUp>();
HttpsServer httpsServer = app.Services.GetRequiredService<HttpsServer>();
if(portProblem is not null) httpsServer.ReportPortProblem(portProblem);

// Must come first: the forwarded headers replace the address of the connection.
app.UseMiddleware<FeedbackAccessMiddleware>();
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

// After the path base, because its rules contain paths, and before everything that answers.
app.UseMiddleware<HttpAccessMiddleware>();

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
OrderLevelManagerApi.RegisterEndpoints(app);
StockHistoryManagerApi.RegisterEndpoints(app);
MailTemplateManagerApi.RegisterEndpoints(app);
DocumentManagerApi.RegisterEndpoints(app);
ImportFileManagerApi.RegisterEndpoints(app);
UpdateManagerApi.RegisterEndpoints(app);
FeedbackManagerApi.RegisterEndpoints(app);
JobManagerApi.RegisterEndpoints(app);
DatabaseCareManagerApi.RegisterEndpoints(app);
HttpsManagerApi.RegisterEndpoints(app);

app.UseHealthChecks("/health");

app.UseClientApplication();

// Kept, because the application is disposed before the end of the start is handled.
IHostApplicationLifetime lifetime = app.Lifetime;
using CancellationTokenRegistration stopping = signals.Token.Register(lifetime.StopApplication);
try
{
    await app.RunAsync().ConfigureAwait(false);
}
catch (OperationCanceledException) when (lifetime.ApplicationStopping.IsCancellationRequested)
{
    // Ended before the web server was listening, so nothing was accepted yet.
}

return restart.IsRequested ? UpdateStartup.RestartExitCode : 0;