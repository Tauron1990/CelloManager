// ReSharper disable All

using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.Core.Tests.Https;

/// <summary>The certificate that CelloManager creates and keeps up to date by itself.</summary>
public sealed class GeneratedCertificateTests : IDisposable
{
    private readonly HttpsFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Fact]
    public void WithoutSettingsNothingIsCreated()
    {
        _fixture.Run();

        Assert.Equal((HttpsState.Off, null, null, null), (_fixture.Status.State, _fixture.Status.Address, _fixture.Status.Problem, _fixture.Status.Certificate));
        Assert.Equal(new HttpsSettings(), _fixture.Status.Settings);
        Assert.False(Directory.Exists(_fixture.HttpsDirectory));
        Assert.Null(_fixture.Server.Certificate);
    }

    [Fact]
    public void CertificateIsCreatedOnceAndSurvivesARestart()
    {
        _fixture.Names.Add("cello.firma.example");
        _fixture.Addresses.Add(IPAddress.Parse("8.8.4.4"));
        _fixture.RunWithHttps();

        HttpsStatus status = _fixture.Status;
        Assert.Equal((HttpsState.Running, "https://BUERO-PC:5001", null, null), (status.State, status.Address, status.Problem, status.Expiry));
        Assert.Equal(HttpsFixture.Start.AddDays(90), status.Certificate!.ExpiresAt);
        Assert.True(status.Certificate.IsGenerated);
        Assert.Empty(status.Certificate.UncoveredNames);
        X509Certificate2 certificate = _fixture.GetCertificate();
        X509Certificate2 root = _fixture.Server.RootCertificate!;
        Assert.False(root.HasPrivateKey);
        Assert.Equal((root.GetCertHashString(), status.Certificate.RootSha1), (status.Certificate.RootSha1, root.GetCertHashString()));
        Assert.Equal(root.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256), status.Certificate.RootSha256);
        Assert.True(TestCertificate.IsTrusted(certificate, root, HttpsFixture.Start));
        Assert.All(["localhost", "buero-pc", "buero-pc.local", "cello.firma.example", "192.168.1.10", "127.0.0.1", "::1"], name => Assert.True(certificate.MatchesHostname(name, false, false), name));
        Assert.False(certificate.MatchesHostname("8.8.4.4", false, false));
        byte[] before = certificate.RawData;

        _fixture.Run();

        Assert.Equal(before, _fixture.GetCertificate().RawData);
        Assert.Equal(root.RawData, _fixture.Server.RootCertificate!.RawData);
    }

    [Fact]
    public void RenewalThirtyDaysBeforeTheEndKeepsTheRoot()
    {
        _fixture.RunWithHttps();
        byte[] root = _fixture.Server.RootCertificate!.RawData;
        byte[] first = _fixture.GetCertificate().RawData;

        _fixture.Pass(TimeSpan.FromDays(59));
        Assert.Equal(first, _fixture.GetCertificate().RawData);
        _fixture.Pass(TimeSpan.FromDays(1));

        Assert.NotEqual(first, _fixture.GetCertificate().RawData);
        Assert.Equal(HttpsFixture.Start.AddDays(150), _fixture.Status.Certificate!.ExpiresAt);
        Assert.Equal(root, _fixture.Server.RootCertificate!.RawData);
        Assert.True(TestCertificate.IsTrusted(_fixture.GetCertificate(), _fixture.Server.RootCertificate, _fixture.Clock.Now));
        Assert.Equal((HttpsState.Running, null, null), (_fixture.Status.State, _fixture.Status.Problem, _fixture.Status.Expiry));
    }

    [Fact]
    public void NewPrivateAddressIsAddedWithoutARestartAndALostOneChangesNothing()
    {
        _fixture.RunWithHttps();
        byte[] root = _fixture.Server.RootCertificate!.RawData;
        _fixture.Addresses[0] = IPAddress.Parse("10.0.0.7");
        _fixture.Pass(TimeSpan.FromSeconds(30));
        byte[] renewed = _fixture.GetCertificate().RawData;
        Assert.True(_fixture.GetCertificate().MatchesHostname("10.0.0.7", false, false));
        Assert.Equal(root, _fixture.Server.RootCertificate!.RawData);

        _fixture.Addresses.Clear();
        _fixture.Pass(TimeSpan.FromSeconds(30));
        _fixture.Addresses.Add(IPAddress.Parse("8.8.8.8"));
        _fixture.Pass(TimeSpan.FromSeconds(30));

        Assert.Equal(renewed, _fixture.GetCertificate().RawData);
    }

    [Fact]
    public void UncoveredNamesAreNamedWhileTheOthersKeepWorking()
    {
        _fixture.RunWithHttps();
        byte[] root = _fixture.Server.RootCertificate!.RawData;
        _fixture.Names[0] = "NEUER-PC";
        _fixture.Names.Add("cello.example");

        _fixture.Run();

        Assert.Equal(HttpsState.Running, _fixture.Status.State);
        Assert.Equal(["NEUER-PC", "cello.example"], _fixture.Status.Certificate!.UncoveredNames);
        Assert.Equal(root, _fixture.Server.RootCertificate!.RawData);
        Assert.True(_fixture.GetCertificate().MatchesHostname("192.168.1.10", false, false));
        // The address must work without a warning.
        Assert.Equal("https://buero-pc.local:5001", _fixture.Status.Address);
    }

    [Fact]
    public void NewRootReplacesBothCertificatesAtOnce()
    {
        _fixture.RunWithHttps();
        byte[] root = _fixture.Server.RootCertificate!.RawData;
        _fixture.Names.Add("cello.example");
        _fixture.Run();

        Assert.Equal(HttpsResult.Done, _fixture.Server.CreateRootCertificate());

        Assert.NotEqual(root, _fixture.Server.RootCertificate!.RawData);
        Assert.Empty(_fixture.Status.Certificate!.UncoveredNames);
        Assert.True(TestCertificate.IsTrusted(_fixture.GetCertificate(), _fixture.Server.RootCertificate, _fixture.Clock.Now));
        Assert.Equal(0, _fixture.Restarts.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MissingOrDamagedRootIsNotReplacedSilently(bool isMissing)
    {
        _fixture.RunWithHttps();
        string file = FindRootFile();
        if(isMissing) File.Delete(file);
        else File.WriteAllText(file, "beschädigt");

        _fixture.Run();

        Assert.Equal(HttpsState.Faulted, _fixture.Status.State);
        Assert.Contains("Stammzertifikat", _fixture.Status.Problem, StringComparison.Ordinal);
        Assert.Null(_fixture.Server.Certificate);
        Assert.Contains(_fixture.Log.Entries, entry => entry.Level == LogLevel.Error);

        Assert.Equal(HttpsResult.Done, _fixture.Server.CreateRootCertificate());
        Assert.Equal((HttpsState.Running, null), (_fixture.Status.State, _fixture.Status.Problem));
    }

    [Fact]
    public void RootDamagedWhileRunningDoesNotInterruptTheWork()
    {
        _fixture.RunWithHttps();
        byte[] certificate = _fixture.GetCertificate().RawData;
        File.WriteAllText(FindRootFile(), "beschädigt");

        _fixture.Pass(TimeSpan.FromSeconds(30));

        Assert.Equal(HttpsState.Running, _fixture.Status.State);
        Assert.Contains("Stammzertifikat", _fixture.Status.Problem, StringComparison.Ordinal);
        Assert.Equal(certificate, _fixture.GetCertificate().RawData);
    }

    [Fact]
    public void DeletedFolderLeadsToNewCertificates()
    {
        _fixture.Configuration["Https:Enabled"] = "true";
        _fixture.Run();
        byte[] root = _fixture.Server.RootCertificate!.RawData;
        Directory.Delete(_fixture.HttpsDirectory, true);

        _fixture.Run();

        Assert.Equal(HttpsState.Running, _fixture.Status.State);
        Assert.NotEqual(root, _fixture.Server.RootCertificate!.RawData);
    }

    [Fact]
    public void ExpiringRootIsAnnounced()
    {
        _fixture.RunWithHttps();
        DateTimeOffset end = HttpsFixture.Start.AddYears(10);

        _fixture.Clock.Now = end.AddDays(-31);
        _fixture.Server.Check();
        Assert.Null(_fixture.Status.Expiry);
        _fixture.Pass(TimeSpan.FromDays(2));
        Assert.Equal(new HttpsExpiry(end, false, true), _fixture.Status.Expiry);
        _fixture.Pass(TimeSpan.FromDays(30));

        Assert.Equal(new HttpsExpiry(end, true, true), _fixture.Status.Expiry);
        Assert.Equal(HttpsState.Running, _fixture.Status.State);
        Assert.NotNull(_fixture.Server.Certificate);
    }

    [Fact]
    public void FailedRenewalKeepsTheCertificateAndIsAnnounced()
    {
        _fixture.RunWithHttps();
        byte[] certificate = _fixture.GetCertificate().RawData;
        string file = Directory.GetFiles(_fixture.HttpsDirectory).Single(path => File.ReadAllText(path).Contains(Encode(certificate), StringComparison.Ordinal));
        // A folder in place of the temporary file makes writing impossible on every system.
        Directory.CreateDirectory(file + ".tmp");

        _fixture.Pass(TimeSpan.FromDays(65));

        Assert.Equal(certificate, _fixture.GetCertificate().RawData);
        Assert.Equal(HttpsState.Running, _fixture.Status.State);
        Assert.NotNull(_fixture.Status.Problem);
        Assert.Equal(new HttpsExpiry(HttpsFixture.Start.AddDays(90), false, false), _fixture.Status.Expiry);

        Directory.Delete(file + ".tmp");
        _fixture.Pass(TimeSpan.FromSeconds(30));
        Assert.Equal((null, null), (_fixture.Status.Problem, _fixture.Status.Expiry));
    }

    [Fact]
    public void UnchangedStateIsNotPublishedAgain()
    {
        _fixture.Names.Add("new.example");
        _fixture.RunWithHttps();
        HttpsStatus before = _fixture.Status;

        _fixture.Pass(TimeSpan.FromSeconds(30));
        _fixture.Pass(TimeSpan.FromSeconds(30));

        Assert.Equal(before, _fixture.Status);
    }

    private static string Encode(byte[] certificate) => Convert.ToBase64String(certificate)[..60];

    private string FindRootFile()
    {
        string root = Encode(_fixture.Server.RootCertificate!.RawData);
        return Directory.GetFiles(_fixture.HttpsDirectory).Single(path => File.ReadAllText(path).Contains(root, StringComparison.Ordinal));
    }
}
