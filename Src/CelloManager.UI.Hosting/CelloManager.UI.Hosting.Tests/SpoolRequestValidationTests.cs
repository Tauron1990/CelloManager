// ReSharper disable All
using System.Net;
using System.Reflection;
using System.Text;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Xunit;

// ReSharper disable SuspiciousTypeConversion.Global

namespace CelloManager.UI.Hosting.Tests;

public sealed class SpoolRequestValidationTests
{
    private const string Id = "810843a9-a195-45eb-859d-2def0b8b059d";
    private const string Spool = $$"""{"id":"{{Id}}","name":"50","category":"Matt","amount":2,"needAmount":5}""";

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"name":"60","category":"Matt","amount":7,"needAmount":5}""")]
    [InlineData("""{"oldData":null,"name":"60","category":"Matt","amount":7,"needAmount":5}""")]
    [InlineData("""{"oldData":{},"name":"60","category":"Matt","amount":7,"needAmount":5}""")]
    [InlineData("""{"oldData":{"name":"50","category":"Matt","amount":2,"needAmount":5},"amount":7,"needAmount":5}""")]
    [InlineData($$"""{"oldData":{"id":"{{Id}}","category":"Matt","amount":2,"needAmount":5},"amount":7,"needAmount":5}""")]
    [InlineData($$"""{"oldData":{"id":"{{Id}}","name":"50","amount":2,"needAmount":5},"amount":7,"needAmount":5}""")]
    [InlineData($$"""{"oldData":{"id":"{{Id}}","name":"50","category":"Matt","needAmount":5},"amount":7,"needAmount":5}""")]
    [InlineData($$"""{"oldData":{{Spool}},"needAmount":5}""")]
    [InlineData($$"""{"oldData":{{Spool}},"amount":7}""")]
    public Task IncompleteUpdate_ReturnsBadRequest(string json) => AssertRejected("update", json);

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"name":"60","category":"Matt"}""")]
    [InlineData("""{"old":null,"name":"60","category":"Matt"}""")]
    [InlineData("""{"old":{},"name":"60","category":"Matt"}""")]
    [InlineData("""{"old":{"name":"50","category":"Matt","amount":2,"needAmount":5},"name":"60","category":"Matt"}""")]
    public Task IncompleteValidateModify_ReturnsBadRequest(string json) => AssertRejected("validate-modify", json);

    [Theory]
    [InlineData("update", $$"""{"oldData":{{Spool}},"name":"60","category":"Matt","amount":7,"needAmount":5}""", nameof(ISpoolManager.UpdateSpool))]
    [InlineData("update", $$"""{"oldData":{{Spool}},"amount":7,"needAmount":5}""", nameof(ISpoolManager.UpdateSpool))]
    [InlineData("validate-modify", $$"""{"old":{{Spool}},"name":"60","category":"Matt"}""", nameof(ISpoolManager.ValidateModifyName))]
    [InlineData("validate-modify", $$"""{"old":{{Spool}}}""", nameof(ISpoolManager.ValidateModifyName))]
    public async Task CompleteRequest_ReturnsTheResultOfTheManager(string route, string json, string expectedCall)
    {
        (HttpStatusCode status, string body, RecordingSpoolManager manager) = await Send(route, json);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("true", body);
        Assert.Equal(expectedCall, Assert.Single(manager.Calls).Method);
    }

    [Fact]
    public async Task Increment_ReadsTheSpoolFromTheBody()
    {
        (HttpStatusCode status, _, RecordingSpoolManager manager) = await Send("increment", Spool);

        Assert.Equal(HttpStatusCode.OK, status);
        (string method, object?[] arguments) = Assert.Single(manager.Calls);
        Assert.Equal(nameof(ISpoolManager.RunIncrement), method);
        Assert.Equal(new SpoolData(Guid.Parse(Id), "50", "Matt", 2, 5), Assert.Single(arguments));
    }

    private static async Task AssertRejected(string route, string json)
    {
        (HttpStatusCode status, _, RecordingSpoolManager manager) = await Send(route, json);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Empty(manager.Calls);
    }

    private static async Task<(HttpStatusCode Status, string Body, RecordingSpoolManager Manager)> Send(string route, string json)
    {
        ISpoolManager manager = DispatchProxy.Create<ISpoolManager, RecordingSpoolManager>();
        await using IsolatedHostFactory factory = new(manager);
        using HttpClient client = factory.CreateClient();
        HttpMethod method = route == "update" ? HttpMethod.Patch : HttpMethod.Post;
        using HttpRequestMessage request = new(method, $"/api/spool-manager/{route}");
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), (RecordingSpoolManager)manager);
    }

    private class RecordingSpoolManager : DispatchProxy
    {
        public List<(string Method, object?[] Arguments)> Calls { get; } = [];

        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Calls.Add((targetMethod!.Name, args ?? []));
            return targetMethod.ReturnType == typeof(Task<bool>) ? Task.FromResult(true) : Task.CompletedTask;
        }
    }
}