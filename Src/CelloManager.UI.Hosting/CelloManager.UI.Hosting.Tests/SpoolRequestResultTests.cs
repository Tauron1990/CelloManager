// ReSharper disable All
using System.Net;
using System.Reflection;
using System.Text;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

public sealed class SpoolRequestResultTests
{
    private const string Spool = """{"id":"810843a9-a195-45eb-859d-2def0b8b059d","name":"50","category":"Matt","amount":2,"needAmount":5}""";

    [Theory]
    [InlineData("update", $$"""{"oldData":{{Spool}},"name":"60","category":"Matt","amount":7,"needAmount":5}""")]
    [InlineData("validate-modify", $$"""{"old":{{Spool}},"name":"60","category":"Matt"}""")]
    public async Task CompleteRequest_ReturnsFalseWhenTheManagerDeclines(string route, string json)
    {
        await using IsolatedHostFactory factory = new(DispatchProxy.Create<ISpoolManager, DecliningSpoolManager>());
        using HttpClient client = factory.CreateClient();
        HttpMethod method = route == "update" ? HttpMethod.Patch : HttpMethod.Post;
        using HttpRequestMessage request = new(method, $"/api/spool-manager/{route}");
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("false", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private class DecliningSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod!.ReturnType == typeof(Task<bool>) ? Task.FromResult(false) : Task.CompletedTask;
    }
}