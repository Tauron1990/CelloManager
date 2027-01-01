// ReSharper disable All

using System.Security.Cryptography.X509Certificates;
using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.Core.Tests.Https;

/// <summary>A certificate from an own file, which stays where it is.</summary>
public sealed class OwnCertificateTests : IDisposable
{
    private const string Password = "geheim-Ü1";

    private static readonly DateTimeOffset End = HttpsFixture.Start.AddDays(200);

    private readonly HttpsFixture _fixture = new();
    private readonly X509Certificate2 _certificate = TestCertificate.Create(HttpsFixture.Computer, End);

    public void Dispose()
    {
        _fixture.Dispose();
        _certificate.Dispose();
    }

    [Theory]
    [InlineData("pfx", null, false)]
    [InlineData("pfx", Password, false)]
    [InlineData("pfx", Password, true)]
    [InlineData("pem", null, false)]
    [InlineData("pem", Password, true)]
    [InlineData("single", null, false)]
    public void EveryKindOfFileCanBeUsed(string kind, string? password, bool isRsa)
    {
        using X509Certificate2 certificate = TestCertificate.Create(HttpsFixture.Computer, End, isRsa: isRsa);
        string file = _fixture.GetPath("eigenes.p12");
        string? keyFile = null;
        if(kind == "pfx") TestCertificate.WritePfx(file, certificate, password);
        else if(kind == "single") File.WriteAllText(file, TestCertificate.GetKeyPem(certificate) + "\n" + certificate.ExportCertificatePem());
        else
        {
            File.WriteAllText(file, certificate.ExportCertificatePem());
            keyFile = _fixture.GetPath("eigenes.key");
            File.WriteAllText(keyFile, TestCertificate.GetKeyPem(certificate, password));
        }

        _fixture.RunWithHttps(file, keyFile, password);

        Assert.Equal(certificate.RawData, _fixture.GetCertificate().RawData);
        Assert.True(_fixture.GetCertificate().HasPrivateKey);
        HttpsStatus status = _fixture.Status;
        Assert.Equal((HttpsState.Running, null), (status.State, status.Problem));
        Assert.Equal((file, keyFile, password is not null), (status.Settings.CertificateFile, status.Settings.KeyFile, status.Settings.HasPassword));
        Assert.Equal((false, End, null, null), (status.Certificate!.IsGenerated, status.Certificate.ExpiresAt, status.Certificate.RootSha1, status.Certificate.RootSha256));
        Assert.Empty(status.Certificate.UncoveredNames);
        Assert.Null(_fixture.Server.RootCertificate);
    }

    [Theory]
    [InlineData("missing", HttpsField.CertificateFile)]
    [InlineData("damaged", HttpsField.CertificateFile)]
    [InlineData("without-key", HttpsField.CertificateFile)]
    [InlineData("pem-without-key", HttpsField.CertificateFile)]
    [InlineData("foreign-key", HttpsField.KeyFile)]
    [InlineData("missing-key-file", HttpsField.KeyFile)]
    [InlineData("client", HttpsField.CertificateFile)]
    [InlineData("expired", HttpsField.CertificateFile)]
    [InlineData("wrong-password", HttpsField.Password)]
    [InlineData("no-password", HttpsField.Password)]
    [InlineData("relative", HttpsField.CertificateFile)]
    public void UnusableFileChangesNothingAndNamesTheReasonAtItsField(string problem, HttpsField field)
    {
        string file = CreateUnusableFile(problem, out string? keyFile, out string? password);
        _fixture.Run();
        HttpsStatus before = _fixture.Status;

        HttpsResult result = _fixture.Server.TurnOn(new HttpsInput(5001, file, keyFile, password));

        Assert.Equal((HttpsOutcome.Rejected, field), (result.Outcome, result.Field));
        Assert.False(string.IsNullOrWhiteSpace(result.Reason));
        Assert.Equal(before, _fixture.Status);
        Assert.Equal(HttpsState.Off, _fixture.Run().Status.State);
        Assert.False(_fixture.Status.Settings.IsEnabled);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("damaged")]
    [InlineData("without-key")]
    [InlineData("wrong-password")]
    public void UnusableFileAtTheStartIsAFaultThatEndsWithAUsableFile(string problem)
    {
        string file = CreateUnusableFile(problem, out string? keyFile, out string? password);
        _fixture.Configuration["Https:Enabled"] = "true";
        _fixture.Configuration["Https:CertificateFile"] = file;
        _fixture.Configuration["Https:KeyFile"] = keyFile;
        _fixture.Configuration["Https:Password"] = password;

        _fixture.Run();

        Assert.Equal(HttpsState.Faulted, _fixture.Status.State);
        Assert.False(string.IsNullOrWhiteSpace(_fixture.Status.Problem));
        Assert.Null(_fixture.Server.Certificate);
        Assert.Contains(_fixture.Log.Entries, entry => entry.Level == LogLevel.Error && entry.Text.Contains(_fixture.Status.Problem!, StringComparison.Ordinal));
        int messages = _fixture.Log.Entries.Count;
        _fixture.Pass(TimeSpan.FromSeconds(30));
        Assert.Equal(messages, _fixture.Log.Entries.Count);

        TestCertificate.WritePfx(file, _certificate, password);
        _fixture.Pass(TimeSpan.FromSeconds(30));
        Assert.Equal((HttpsState.Running, null), (_fixture.Status.State, _fixture.Status.Problem));
    }

    [Fact]
    public void KeyFileWithoutCertificateFileIsAFault()
    {
        _fixture.Configuration["Https:Enabled"] = "true";
        _fixture.Configuration["Https:KeyFile"] = _fixture.GetPath("eigenes.key");

        Assert.Equal(HttpsState.Faulted, _fixture.Run().Status.State);
    }

    [Fact]
    public void ReplacedFileIsUsedWithoutARestart()
    {
        string file = _fixture.AddPfx("eigenes.pfx", _certificate, Password);
        _fixture.RunWithHttps(file, null, Password);
        DateTime written = File.GetLastWriteTimeUtc(file);
        using X509Certificate2 next = TestCertificate.Create(HttpsFixture.Computer, End.AddDays(100));
        TestCertificate.WritePfx(file, next, Password);
        // Copying can keep the time of the original.
        File.SetLastWriteTimeUtc(file, written);

        _fixture.Pass(TimeSpan.FromSeconds(30));

        Assert.Equal(next.RawData, _fixture.GetCertificate().RawData);
        Assert.Equal(End.AddDays(100), _fixture.Status.Certificate!.ExpiresAt);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("damaged")]
    [InlineData("expired")]
    [InlineData("wrong-password")]
    public void UnusableReplacementKeepsThePreviousCertificateUntilTheRestart(string problem)
    {
        string file = _fixture.AddPfx("eigenes.pfx", _certificate, Password);
        _fixture.RunWithHttps(file, null, Password);
        if(problem == "missing") File.Delete(file);
        else if(problem == "damaged") File.WriteAllText(file, "beschädigt");
        else
        {
            using X509Certificate2 next = TestCertificate.Create(HttpsFixture.Computer, problem == "expired" ? HttpsFixture.Start.AddDays(-1) : End);
            TestCertificate.WritePfx(file, next, problem == "expired" ? Password : "anderes");
        }

        _fixture.Pass(TimeSpan.FromSeconds(30));
        _fixture.Pass(TimeSpan.FromSeconds(30));

        Assert.Equal(_certificate.RawData, _fixture.GetCertificate().RawData);
        Assert.Equal(HttpsState.Running, _fixture.Status.State);
        Assert.False(string.IsNullOrWhiteSpace(_fixture.Status.Problem));
        Assert.Single(_fixture.Log.Entries, entry => entry.Level == LogLevel.Warning);

        _fixture.Run();
        // An expired certificate is better than none.
        Assert.Equal(problem == "expired" ? HttpsState.Running : HttpsState.Faulted, _fixture.Status.State);
    }

    [Fact]
    public void EndIsAnnouncedThirtyDaysBeforeAndTheExpiredCertificateStaysInUse()
    {
        _fixture.RunWithHttps(_fixture.AddPfx("eigenes.pfx", _certificate));

        _fixture.Pass(TimeSpan.FromDays(169));
        Assert.Null(_fixture.Status.Expiry);
        _fixture.Pass(TimeSpan.FromDays(1));
        Assert.Equal(new HttpsExpiry(End, false, false), _fixture.Status.Expiry);
        _fixture.Pass(TimeSpan.FromDays(31));

        Assert.Equal(new HttpsExpiry(End, true, false), _fixture.Status.Expiry);
        Assert.Equal(HttpsState.Running, _fixture.Status.State);
        Assert.Equal(_certificate.RawData, _fixture.GetCertificate().RawData);
        Assert.Equal(HttpsState.Running, _fixture.Run().Status.State);
        Assert.Equal(_certificate.RawData, _fixture.GetCertificate().RawData);
    }

    [Fact]
    public void ForeignComputerNameIsOnlyAHintAndTheAddressUsesTheCertificate()
    {
        _fixture.Names.Add("cello.firma.example");
        using X509Certificate2 certificate = TestCertificate.Create("*.firma.example", End);

        _fixture.RunWithHttps(_fixture.AddPfx("eigenes.pfx", certificate));

        Assert.Equal((HttpsState.Running, null), (_fixture.Status.State, _fixture.Status.Problem));
        Assert.Equal([HttpsFixture.Computer], _fixture.Status.Certificate!.UncoveredNames);
        Assert.Equal("https://cello.firma.example:5001", _fixture.Status.Address);
    }

    private string CreateUnusableFile(string problem, out string? keyFile, out string? password)
    {
        string file = _fixture.GetPath("eigenes.pfx");
        (keyFile, password) = (null, null);
        switch (problem)
        {
            case "damaged":
                File.WriteAllText(file, "kein Zertifikat");
                break;
            case "without-key":
                File.WriteAllBytes(file, new X509Certificate2Collection(X509CertificateLoader.LoadCertificate(_certificate.RawData)).Export(X509ContentType.Pkcs12)!);
                break;
            case "pem-without-key":
                File.WriteAllText(file, _certificate.ExportCertificatePem());
                break;
            case "foreign-key":
                using (X509Certificate2 other = TestCertificate.Create("other", End))
                {
                    keyFile = _fixture.GetPath("eigenes.key");
                    File.WriteAllText(file, _certificate.ExportCertificatePem());
                    File.WriteAllText(keyFile, TestCertificate.GetKeyPem(other));
                }

                break;
            case "missing-key-file":
                keyFile = _fixture.GetPath("eigenes.key");
                File.WriteAllText(file, _certificate.ExportCertificatePem());
                break;
            case "client" or "expired":
                using (X509Certificate2 other = TestCertificate.Create(HttpsFixture.Computer, problem == "client" ? End : HttpsFixture.Start.AddDays(-1), problem == "client" ? TestCertificate.ClientAuthentication : null))
                {
                    TestCertificate.WritePfx(file, other, null);
                }

                break;
            case "wrong-password" or "no-password":
                TestCertificate.WritePfx(file, _certificate, Password);
                password = problem == "no-password" ? null : "falsch";
                break;
            case "relative":
                return "eigenes.pfx";
        }

        return file;
    }
}
