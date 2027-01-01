// ReSharper disable All

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using ColloManager.Services.Logic.Https;
using Xunit;

namespace CelloManager.Core.Tests.Https;

/// <summary>Damaged settings and unusable names must not have more consequences than necessary.</summary>
public sealed class HttpsRobustnessTests : IDisposable
{
    private readonly HttpsFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReplacingUnreadableSettingsNeverRestartsWithoutAQuestion(bool isHttpOpened)
    {
        _fixture.CanRestart = true;
        Directory.CreateDirectory(_fixture.HttpsDirectory);
        File.WriteAllText(Path.Combine(_fixture.HttpsDirectory, "settings.json"), "{");
        _fixture.Run();

        // The options ask only if HTTPS is turned on or off or the port changes.
        HttpsResult result = isHttpOpened ? _fixture.Server.SetAllowHttp(true) : _fixture.Server.TurnOn(new HttpsInput(5001));

        Assert.Equal(HttpsResult.Done, result);
        Assert.Equal(HttpsRestart.ByHand, _fixture.Status.Restart);
        Assert.Equal(isHttpOpened, _fixture.Server.Access.Current is not null);
        Assert.Equal((HttpsState.Running, HttpsRestart.None), (_fixture.Run().Status.State, _fixture.Status.Restart));
    }

    [Theory]
    [InlineData("zwei..punkte")]
    [InlineData("ein-viel-zu-langer-name-mit-mehr-als-dreiundsechzig-zeichen-in-einem-teil")]
    public void UnusableTrustedNameDoesNotDisturbTheOthers(string name)
    {
        _fixture.Names.Add(name);

        _fixture.RunWithHttps();

        Assert.Equal((HttpsState.Running, (string?)null), (_fixture.Status.State, _fixture.Status.Problem));
        Assert.True(_fixture.GetCertificate().MatchesHostname(HttpsFixture.Computer));
    }

    [Fact]
    public void OwnFileWithUnreadableNamesIsRejectedAtItsField()
    {
        using X509Certificate2 broken = CreateWithUnreadableNames();
        string file = _fixture.AddPfx("kaputt.pfx", broken);
        _fixture.Run();

        HttpsResult result = _fixture.Server.TurnOn(new HttpsInput(5001, file));

        Assert.Equal((HttpsOutcome.Rejected, HttpsField.CertificateFile), (result.Outcome, result.Field));
        Assert.False(_fixture.Status.Settings.IsEnabled);
    }

    [Fact]
    public void ReplacementWithUnreadableNamesKeepsThePreviousCertificate()
    {
        using X509Certificate2 own = TestCertificate.Create(HttpsFixture.Computer, HttpsFixture.Start.AddDays(100));
        using X509Certificate2 broken = CreateWithUnreadableNames();
        string file = _fixture.AddPfx("eigenes.pfx", own);
        _fixture.RunWithHttps(file);

        _fixture.AddPfx("eigenes.pfx", broken);
        for (int check = 0; check < 3; check++) _fixture.Pass(TimeSpan.FromSeconds(30));

        Assert.Equal(HttpsState.Running, _fixture.Status.State);
        Assert.NotNull(_fixture.Status.Problem);
        Assert.DoesNotContain("unerwartet", _fixture.Status.Problem, StringComparison.Ordinal);
        Assert.Equal(own.Thumbprint, _fixture.GetCertificate().Thumbprint);
        // The key must still be that of the certificate; a new one could have taken its place in the key store.
        using ECDsa key = _fixture.GetCertificate().GetECDsaPrivateKey()!;
        using ECDsa publicKey = own.GetECDsaPublicKey()!;
        byte[] data = [1, 2, 3];
        Assert.True(publicKey.VerifyData(data, key.SignData(data, HashAlgorithmName.SHA256), HashAlgorithmName.SHA256));
    }

    [Fact]
    public void ConnectionsOfAnOwnFileNeverLookForIssuersInTheNetwork()
    {
        using X509Certificate2 own = TestCertificate.Create(HttpsFixture.Computer, HttpsFixture.Start.AddDays(100));

        _fixture.RunWithHttps(_fixture.AddPfx("eigenes.pfx", own));

        // Without a prepared chain, every connection builds its own and may download missing issuers.
        Assert.NotNull(_fixture.Server.Certificate?.Chain);
    }

    private static X509Certificate2 CreateWithUnreadableNames()
    {
        using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        CertificateRequest request = new("CN=Kaputt", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509Extension("2.5.29.17", [1, 2, 3], critical: false));
        return request.CreateSelfSigned(HttpsFixture.Start.AddDays(-1), HttpsFixture.Start.AddDays(100));
    }
}
