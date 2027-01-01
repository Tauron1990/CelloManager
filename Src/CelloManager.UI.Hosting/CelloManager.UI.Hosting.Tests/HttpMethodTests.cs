// ReSharper disable All

using System.Net;
using System.Reflection;
using System.Text;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Covers that changes use the HTTP method that matches their behavior and that the former POST routes are gone.</summary>
public sealed class HttpMethodTests
{
    private const string Id = "810843a9-a195-45eb-859d-2def0b8b059d";
    private const string Spool = $$"""{"id":"{{Id}}","name":"50","category":"Matt","amount":2,"needAmount":5}""";
    private const string SpoolUpdate = $$"""{"oldData":{{Spool}},"amount":7,"needAmount":5}""";
    private const string Price = $$"""{"id":"{{Id}}","name":"Matt","price":3,"lenght":10}""";
    private const string MailSettings = """{"recipient":"a@example.com","subject":"Bestellung","salutation":"Hallo","template":"{{ anrede }}","openOnOrder":true}""";

    private const string Levels = """{"levels":[{"minNeed":1,"missing":2}]}""";

    private const string Template = $$"""{"id":"{{Id}}","name":"Test","recipient":"","subject":"x","fields":[],"positionFields":[],"positionLine":"","text":"x"}""";

    private const string DeleteSpool = $"/api/spool-manager/delete/{Id}";
    private const string UpdateSpool = "/api/spool-manager/update";
    private const string UpdatePrice = "/api/spool-price-manager/update";
    private const string SaveSettings = "/api/order-mail-manager/settings";
    private const string SaveLevels = "/api/order-level-manager/settings";
    private const string SaveTemplate = "/api/mail-template-manager/save";
    private const string DeleteTemplate = $"/api/mail-template-manager/delete/{Id}";
    private const string PreviewTemplate = "/api/mail-template-manager/preview";

    [Theory]
    [InlineData(true, "true")]
    [InlineData(false, "false")]
    public async Task Delete_TakesTheIdFromTheRouteAndReturnsTheResult(bool deleted, string expectedBody)
    {
        (HttpStatusCode status, string body, RecordingSpoolManager manager) = await Send("DELETE", DeleteSpool, result: deleted);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(expectedBody, body);
        (string method, object?[] arguments) = Assert.Single(manager.Calls);
        Assert.Equal(nameof(ISpoolManager.Delete), method);
        Assert.Equal(EntityId.From(Guid.Parse(Id)), Assert.Single(arguments));
    }

    [Fact]
    public async Task DeleteWithInvalidId_ReturnsBadRequest()
    {
        (HttpStatusCode status, _, RecordingSpoolManager manager) = await Send("DELETE", "/api/spool-manager/delete/no-id");

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Empty(manager.Calls);
    }

    [Fact]
    public async Task PatchedSpool_ReachesTheManager()
    {
        (HttpStatusCode status, string body, RecordingSpoolManager manager) = await Send("PATCH", UpdateSpool, SpoolUpdate);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("true", body);
        Assert.Equal(nameof(ISpoolManager.UpdateSpool), Assert.Single(manager.Calls).Method);
    }

    [Theory]
    [InlineData(UpdatePrice, Price)]
    [InlineData(SaveSettings, MailSettings)]
    [InlineData(SaveLevels, Levels)]
    [InlineData(SaveTemplate, Template)]
    public async Task ReplacedValues_AreAcceptedWithPut(string path, string json)
        => Assert.Equal(HttpStatusCode.OK, (await Send("PUT", path, json)).Status);

    [Theory]
    [InlineData("PATCH", UpdateSpool)]
    [InlineData("PUT", UpdatePrice)]
    [InlineData("PUT", SaveSettings)]
    [InlineData("PUT", SaveLevels)]
    [InlineData("PUT", SaveTemplate)]
    public async Task IncompleteChange_ReturnsBadRequest(string method, string path)
        => Assert.Equal(HttpStatusCode.BadRequest, (await Send(method, path, "{}")).Status);

    [Theory]
    [InlineData("/api/mail-template-manager/delete/no-id", HttpStatusCode.BadRequest)]
    [InlineData(DeleteTemplate, HttpStatusCode.NotFound)]
    public async Task DeleteOfAMissingTemplate_ReturnsItsStatus(string path, HttpStatusCode expected)
    {
        (HttpStatusCode status, _, _) = await Send("DELETE", path);

        Assert.Equal(expected, status);
    }

    [Theory]
    [InlineData(DeleteSpool, Spool)]
    [InlineData(UpdateSpool, SpoolUpdate)]
    [InlineData(UpdatePrice, Price)]
    [InlineData(SaveSettings, MailSettings)]
    public async Task FormerPost_IsNotAllowed(string path, string json)
    {
        (HttpStatusCode status, _, RecordingSpoolManager manager) = await Send("POST", path, json);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, status);
        Assert.Empty(manager.Calls);
    }

    [Theory]
    [InlineData("DELETE", DeleteSpool, null)]
    [InlineData("PATCH", UpdateSpool, SpoolUpdate)]
    [InlineData("PUT", UpdatePrice, Price)]
    [InlineData("PUT", SaveSettings, MailSettings)]
    [InlineData("PUT", SaveLevels, Levels)]
    [InlineData("PUT", SaveTemplate, Template)]
    [InlineData("DELETE", DeleteTemplate, null)]
    [InlineData("POST", PreviewTemplate, Template)]
    public async Task ForeignOrigin_MayNotChangeAnything(string method, string path, string? json)
    {
        (HttpStatusCode status, _, RecordingSpoolManager manager) = await Send(method, path, json, "http://evil.example");

        Assert.Equal(HttpStatusCode.Forbidden, status);
        Assert.Empty(manager.Calls);
    }

    private static async Task<(HttpStatusCode Status, string Body, RecordingSpoolManager Manager)> Send(
        string method, string path, string? json = null, string? origin = null, bool result = true)
    {
        ISpoolManager manager = DispatchProxy.Create<ISpoolManager, RecordingSpoolManager>();
        RecordingSpoolManager recorder = (RecordingSpoolManager)(object)manager;
        recorder.Result = result;
        await using IsolatedHostFactory factory = new(manager);
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = new(new HttpMethod(method), path);
        if(json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        if(origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), recorder);
    }

    private class RecordingSpoolManager : DispatchProxy
    {
        public List<(string Method, object?[] Arguments)> Calls { get; } = [];

        public bool Result { get; set; }

        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Calls.Add((targetMethod!.Name, args ?? []));
            return targetMethod.ReturnType == typeof(Task<bool>) ? Task.FromResult(Result) : Task.CompletedTask;
        }
    }
}
