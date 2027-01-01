// ReSharper disable All

using System.Net;
using System.Security.Cryptography.X509Certificates;
using CelloManager.Core.Logic.Https;
using Xunit;

namespace CelloManager.Core.Tests.Https;

/// <summary>What the certificates of CelloManager are valid for, judged by the certificate check of the system.</summary>
public sealed class CertificateAuthorityTests
{
    private static readonly DateTimeOffset Now = HttpsFixture.Start;
    private static readonly string[] Names = ["BUERO-PC", "buero-pc.local", "localhost", "cello.firma.example", "büro-pc", "192.168.1.10"];

    [Fact]
    public void RootIsValidForTenYearsAndCanOnlyIssueServerCertificates()
    {
        using X509Certificate2 root = CertificateAuthority.CreateRoot("BUERO-PC", Names, Now);

        Assert.Equal(Now.AddYears(10), new DateTimeOffset(root.NotAfter.ToUniversalTime()));
        Assert.Contains("BUERO-PC", root.Subject, StringComparison.Ordinal);
        X509BasicConstraintsExtension constraints = Assert.Single(root.Extensions.OfType<X509BasicConstraintsExtension>());
        Assert.Equal((true, true, 0), (constraints.CertificateAuthority, constraints.HasPathLengthConstraint, constraints.PathLengthConstraint));
        Assert.True(root.HasPrivateKey);
    }

    [Fact]
    public void ServerIsTrustedForItsNamesAndAddressesForNinetyDays()
    {
        using X509Certificate2 root = CertificateAuthority.CreateRoot("BUERO-PC", Names, Now);
        using X509Certificate2 server = CertificateAuthority.CreateServer(root, CertificateAuthority.NormalizeNames(Names), [IPAddress.Parse("192.168.1.10"), IPAddress.Parse("fd00::5"), IPAddress.Loopback], Now);

        Assert.Equal(Now.AddDays(90), new DateTimeOffset(server.NotAfter.ToUniversalTime()));
        Assert.True(TestCertificate.IsTrusted(server, root, Now));
        Assert.True(TestCertificate.IsTrusted(server, root, Now.AddDays(89)));
        Assert.All(["buero-pc", "buero-pc.local", "localhost", "cello.firma.example", "xn--bro-pc-3ya", "192.168.1.10", "fd00::5", "127.0.0.1"], name => Assert.True(server.MatchesHostname(name, false, false), name));
        Assert.False(server.MatchesHostname("other-pc", false, false));
        Assert.DoesNotContain(server.Extensions.OfType<X509BasicConstraintsExtension>(), constraints => constraints.CertificateAuthority);
    }

    [Theory]
    [InlineData("BUERO-PC", null, true)]
    [InlineData("cello.firma.example", null, true)]
    [InlineData(null, "10.20.30.40", true)]
    [InlineData(null, "172.31.0.1", true)]
    [InlineData(null, "169.254.1.1", true)]
    [InlineData(null, "fe80::1", true)]
    [InlineData("www.google.com", null, false)]
    [InlineData("firma.example", null, false)]
    [InlineData("*.com", null, false)]
    [InlineData(null, "8.8.8.8", false)]
    [InlineData(null, "172.32.0.1", false)]
    [InlineData(null, "192.169.0.1", false)]
    [InlineData(null, "2001:4860:4860::8888", false)]
    public void StolenRootCannotConfirmForeignNamesOrPublicAddresses(string? name, string? address, bool isTrusted)
    {
        using X509Certificate2 root = CertificateAuthority.CreateRoot("BUERO-PC", Names, Now);
        using X509Certificate2 issued = TestCertificate.Issue(root, name is null ? ["localhost"] : ["localhost", name], address is null ? [] : [address]);

        Assert.Equal(isTrusted, TestCertificate.IsTrusted(issued, root, Now));
    }

    [Theory]
    [InlineData("buero-pc", true)]
    [InlineData("LOCALHOST", true)]
    [InlineData("xn--bro-pc-3ya", true)]
    [InlineData("new-pc", false)]
    [InlineData("xbuero-pc", false)]
    public void RootKnowsWhichNamesItCovers(string name, bool isCovered)
    {
        using X509Certificate2 root = CertificateAuthority.CreateRoot("BUERO-PC", Names, Now);

        Assert.Equal(isCovered, CertificateAuthority.Covers(root, name));
    }

    [Fact]
    public void ServerNeverOutlivesTheRoot()
    {
        using X509Certificate2 root = CertificateAuthority.CreateRoot("BUERO-PC", Names, Now);
        DateTimeOffset later = Now.AddYears(10).AddDays(-20);
        using X509Certificate2 server = CertificateAuthority.CreateServer(root, ["localhost"], [], later);

        Assert.Equal(root.NotAfter, server.NotAfter);
        Assert.True(TestCertificate.IsTrusted(server, root, later));
    }
}
