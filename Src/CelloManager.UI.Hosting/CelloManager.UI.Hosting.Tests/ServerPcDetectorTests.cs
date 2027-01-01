// ReSharper disable All

using System.Net;
using CelloManager.UI.Hosting.Services;
using ColloManager.Services.Logic.Feedback;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Which connections count as the PC of the server.</summary>
public sealed class ServerPcDetectorTests
{
    [Theory]
    [InlineData("127.0.0.1", "127.0.0.1")]
    [InlineData("127.0.0.5", "127.0.0.1")]
    [InlineData("::1", "::1")]
    [InlineData("::ffff:127.0.0.1", "::ffff:127.0.0.1")]
    [InlineData("::ffff:127.0.0.5", "::ffff:127.0.0.1")]
    [InlineData("192.168.1.10", "192.168.1.10")]
    [InlineData("::ffff:192.168.1.10", "192.168.1.10")]
    [InlineData("192.168.1.10", "::ffff:192.168.1.10")]
    [InlineData("fd00::10", "fd00::10")]
    [InlineData("fe80::10%4", "fe80::10%7")]
    public void OwnAddress_IsThePcOfTheServer(string remote, string local) => Assert.Equal(FeedbackAccess.ServerPc, Detect(remote, local));

    [Theory]
    [InlineData("192.168.1.11", "192.168.1.10")]
    [InlineData("::ffff:192.168.1.11", "::ffff:192.168.1.10")]
    [InlineData("fe80::11%4", "fe80::10%4")]
    [InlineData("192.168.1.11", "127.0.0.1")]
    [InlineData("0.0.0.0", "192.168.1.10")]
    public void OtherAddress_MayOnlyRead(string remote, string local) => Assert.Equal(FeedbackAccess.ReadOnly, Detect(remote, local));

    [Theory]
    [InlineData(null, null)]
    [InlineData("127.0.0.1", null)]
    [InlineData(null, "127.0.0.1")]
    public void UnknownAddress_MayOnlyRead(string? remote, string? local) => Assert.Equal(FeedbackAccess.ReadOnly, Detect(remote, local));

    [Theory]
    [InlineData("X-Forwarded-For")]
    [InlineData("x-forwarded-for")]
    [InlineData("X-Forwarded-Proto")]
    [InlineData("X-Forwarded-Host")]
    [InlineData("X-Forwarded-Prefix")]
    [InlineData("X-Original-For")]
    [InlineData("X-Original-Proto")]
    [InlineData("X-Real-IP")]
    [InlineData("Forwarded")]
    [InlineData("Via")]
    public void ForwardedRequest_IsNeverThePcOfTheServer(string header)
    {
        Assert.Equal(FeedbackAccess.Proxy, Detect("127.0.0.1", "127.0.0.1", context => context.Request.Headers[header] = "127.0.0.1"));
        Assert.Equal(FeedbackAccess.Proxy, Detect("127.0.0.1", "127.0.0.1", context => context.Request.Headers[header] = ""));
    }

    [Theory]
    [InlineData("HTTP/1.0", FeedbackAccess.Proxy)]
    [InlineData("HTTP/1.1", FeedbackAccess.ServerPc)]
    [InlineData("HTTP/2", FeedbackAccess.ServerPc)]
    public void OldProtocol_ComesFromAProxy(string protocol, FeedbackAccess expected)
        => Assert.Equal(expected, Detect("127.0.0.1", "127.0.0.1", context => context.Request.Protocol = protocol));

    [Fact]
    public void NamesInTheRequest_DoNotCount()
    {
        Assert.Equal(FeedbackAccess.ReadOnly, Detect("192.168.1.11", "192.168.1.10", Claim));
        Assert.Equal(FeedbackAccess.ServerPc, Detect("127.0.0.1", "127.0.0.1", context => context.Request.Host = new HostString("anderer-rechner")));

        static void Claim(HttpContext context)
        {
            context.Request.Host = new HostString("localhost");
            context.Request.Headers.Origin = "http://localhost";
            context.Request.Headers["Client-IP"] = "127.0.0.1";
        }
    }

    [Fact]
    public void Container_HasNoPcOfTheServer()
        => Assert.Equal(FeedbackAccess.Container, ServerPcDetector.Detect(CreateContext("127.0.0.1", "127.0.0.1"), new ContainerEnvironment(true)));

    private static FeedbackAccess Detect(string? remote, string? local, Action<HttpContext>? change = null)
    {
        HttpContext context = CreateContext(remote, local);
        change?.Invoke(context);
        return ServerPcDetector.Detect(context, new ContainerEnvironment(false));
    }

    private static HttpContext CreateContext(string? remote, string? local)
    {
        DefaultHttpContext context = new();
        context.Request.Protocol = "HTTP/1.1";
        context.Connection.RemoteIpAddress = remote is null ? null : IPAddress.Parse(remote);
        context.Connection.LocalIpAddress = local is null ? null : IPAddress.Parse(local);
        return context;
    }
}
