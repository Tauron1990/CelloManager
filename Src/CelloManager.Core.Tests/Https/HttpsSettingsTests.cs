// ReSharper disable All

using System.Security.Cryptography.X509Certificates;
using CelloManager.Core.Logic.Https;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Https;
using Xunit;

namespace CelloManager.Core.Tests.Https;

/// <summary>Turning HTTPS on and off, closing HTTP, and the settings of the configuration.</summary>
public sealed class HttpsSettingsTests : IDisposable
{
    private const string Password = "streng-geheim-4711";

    private readonly HttpsFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Fact]
    public void WithoutTheStartScriptTheServerAsksForARestart()
    {
        _fixture.Run();

        Assert.Equal(HttpsResult.Done, _fixture.Server.TurnOn(new HttpsInput(5443)));

        Assert.Equal((HttpsState.Off, HttpsRestart.ByHand), (_fixture.Status.State, _fixture.Status.Restart));
        Assert.Equal(new HttpsSettings(true, 5443), _fixture.Status.Settings);
        Assert.Equal(0, _fixture.Restarts.Count);
        _fixture.Run();
        Assert.Equal((HttpsState.Running, HttpsRestart.None, "https://BUERO-PC:5443"), (_fixture.Status.State, _fixture.Status.Restart, _fixture.Status.Address));

        Assert.Equal(HttpsResult.Done, _fixture.Server.TurnOff());
        Assert.Equal((HttpsState.Running, HttpsRestart.ByHand), (_fixture.Status.State, _fixture.Status.Restart));
        Assert.Equal((HttpsState.Off, HttpsRestart.None), (_fixture.Run().Status.State, _fixture.Status.Restart));
    }

    [Fact]
    public async Task StartedByTheScriptTheServerRestartsByItself()
    {
        _fixture.CanRestart = true;
        _fixture.Run();

        Assert.Equal(HttpsResult.Done, _fixture.Server.TurnOn(new HttpsInput(5001)));

        Assert.Equal((true, HttpsRestart.Running), (_fixture.Status.CanRestart, _fixture.Status.Restart));
        // The nightly care must not begin now.
        Assert.False(_fixture.Work.TryBeginAlone(BackgroundWorkKind.DatabaseCare, out _, out _));
        Assert.Equal(HttpsOutcome.Rejected, _fixture.Server.TurnOff().Outcome);
        using CancellationTokenSource limit = new(TimeSpan.FromSeconds(15));
        while (_fixture.Restarts.Count == 0) await Task.Delay(20, limit.Token);
        Assert.Equal(1, _fixture.Restarts.Count);
    }

    [Fact]
    public void RunningBackgroundWorkIsNotInterrupted()
    {
        _fixture.CanRestart = true;
        _fixture.Run();
        using IDisposable update = _fixture.Work.Begin(BackgroundWorkKind.Update);

        HttpsResult result = _fixture.Server.TurnOn(new HttpsInput(5001));

        Assert.Equal(HttpsOutcome.Rejected, result.Outcome);
        Assert.False(string.IsNullOrWhiteSpace(result.Reason));
        Assert.Equal((false, HttpsRestart.None), (_fixture.Status.Settings.IsEnabled, _fixture.Status.Restart));
        Assert.Equal(HttpsState.Off, _fixture.Run().Status.State);
    }

    [Fact]
    public void AnotherCertificateAppliesWithoutARestart()
    {
        _fixture.CanRestart = true;
        _fixture.Configuration.Clear();
        WriteSettings();
        _fixture.Run();
        using X509Certificate2 own = TestCertificate.Create(HttpsFixture.Computer, HttpsFixture.Start.AddDays(100));
        string file = _fixture.AddPfx("eigenes.pfx", own, Password);

        // Windows puts the path into quotation marks when it is copied.
        Assert.Equal(HttpsResult.Done, _fixture.Server.TurnOn(new HttpsInput(5001, $" \"{file}\" ", null, Password)));
        Assert.Equal(own.RawData, _fixture.GetCertificate().RawData);
        Assert.Equal(file, _fixture.Status.Settings.CertificateFile);

        // The password stays if it is not entered again.
        Assert.Equal(HttpsResult.Done, _fixture.Server.TurnOn(new HttpsInput(5001, file, KeepPassword: true)));
        Assert.Equal(HttpsState.Running, _fixture.Status.State);
        Assert.Equal(HttpsField.Password, _fixture.Server.TurnOn(new HttpsInput(5001, file)).Field);

        Assert.Equal(HttpsResult.Done, _fixture.Server.TurnOn(new HttpsInput(5001)));
        Assert.True(_fixture.Status.Certificate!.IsGenerated);
        Assert.False(_fixture.Status.Settings.HasPassword);
        Assert.Equal((HttpsRestart.None, 0), (_fixture.Status.Restart, _fixture.Restarts.Count));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(65536)]
    [InlineData(HttpsFixture.HttpPort)]
    public void UnusablePortIsRejected(int port)
    {
        _fixture.Run();

        HttpsResult result = _fixture.Server.TurnOn(new HttpsInput(port));

        Assert.Equal((HttpsOutcome.Rejected, HttpsField.Port), (result.Outcome, result.Field));
        Assert.Equal(new HttpsSettings(), _fixture.Status.Settings);
    }

    [Fact]
    public void HttpCanOnlyBeClosedWhileHttpsIsRunning()
    {
        _fixture.Run();
        Assert.Equal(HttpsOutcome.Rejected, _fixture.Server.SetAllowHttp(false).Outcome);
        _fixture.RunWithHttps();
        CancellationToken open = _fixture.Server.Access.Current!.Value;

        Assert.Equal(HttpsResult.Done, _fixture.Server.SetAllowHttp(false));
        Assert.Null(_fixture.Server.Access.Current);
        Assert.True(open.IsCancellationRequested);
        Assert.False(_fixture.Status.Settings.AllowHttp);
        Assert.Null(_fixture.Run().Server.Access.Current);

        // Another certificate does not open HTTP again.
        Assert.Equal(HttpsResult.Done, _fixture.Server.TurnOn(new HttpsInput(5001)));
        Assert.Null(_fixture.Server.Access.Current);

        Assert.Equal(HttpsResult.Done, _fixture.Server.SetAllowHttp(true));
        Assert.False(_fixture.Server.Access.Current!.Value.IsCancellationRequested);
        Assert.NotNull(_fixture.Run().Server.Access.Current);
    }

    [Fact]
    public void FaultKeepsHttpClosedAndItCanStillBeOpened()
    {
        _fixture.RunWithHttps();
        Assert.Equal(HttpsResult.Done, _fixture.Server.SetAllowHttp(false));
        _fixture.Run();

        _fixture.Server.ReportPortProblem("Der Port ist belegt.");

        Assert.Equal((HttpsState.Faulted, "Der Port ist belegt."), (_fixture.Status.State, _fixture.Status.Problem));
        Assert.Null(_fixture.Server.Access.Current);
        Assert.Equal(HttpsResult.Done, _fixture.Server.SetAllowHttp(true));
        Assert.NotNull(_fixture.Server.Access.Current);
        Assert.Equal(HttpsOutcome.Rejected, _fixture.Server.SetAllowHttp(false).Outcome);
    }

    [Fact]
    public void TurningHttpsOffOpensHttp()
    {
        _fixture.RunWithHttps();
        Assert.Equal(HttpsResult.Done, _fixture.Server.SetAllowHttp(false));

        Assert.Equal(HttpsResult.Done, _fixture.Server.TurnOff());

        Assert.NotNull(_fixture.Server.Access.Current);
        Assert.Equal(HttpsOutcome.Rejected, _fixture.Server.SetAllowHttp(false).Outcome);
        Assert.NotNull(_fixture.Run().Server.Access.Current);
        // Turned on again, HTTP is allowed at first.
        Assert.True(_fixture.RunWithHttps().Status.Settings.AllowHttp);
    }

    [Fact]
    public void ConfigurationReplacesTheStoredSettingsCompletelyAndLocksThem()
    {
        _fixture.RunWithHttps();
        Assert.Equal(HttpsResult.Done, _fixture.Server.SetAllowHttp(false));
        _fixture.Configuration["Https:Port"] = "5444";

        _fixture.Run();
        Assert.Equal((HttpsState.Off, true), (_fixture.Status.State, _fixture.Status.IsFixed));
        Assert.Equal(new HttpsSettings(false, 5444), _fixture.Status.Settings);
        Assert.NotNull(_fixture.Server.Access.Current);

        _fixture.Configuration["Https:Enabled"] = "True";
        _fixture.Configuration["Https:AllowHttp"] = "false";
        _fixture.Run();
        Assert.Equal((HttpsState.Running, "https://BUERO-PC:5444"), (_fixture.Status.State, _fixture.Status.Address));
        Assert.Null(_fixture.Server.Access.Current);
        Assert.All(
            [_fixture.Server.TurnOn(new HttpsInput(5001)), _fixture.Server.TurnOff(), _fixture.Server.SetAllowHttp(true)],
            result => Assert.Equal(HttpsOutcome.Rejected, result.Outcome));

        // The stored settings were kept.
        _fixture.Configuration.Clear();
        _fixture.Run();
        Assert.Equal((false, new HttpsSettings(true, AllowHttp: false)), (_fixture.Status.IsFixed, _fixture.Status.Settings));
    }

    [Theory]
    [InlineData("Https:Enabled", "ja")]
    [InlineData("Https:Enabled", "1")]
    [InlineData("Https:Enabled", "")]
    [InlineData("Https:AllowHttp", "nein")]
    [InlineData("Https:Port", "abc")]
    [InlineData("Https:Port", "0")]
    [InlineData("Https:Port", "65536")]
    [InlineData("Https:Port", "5001.0")]
    public void InvalidConfigurationPreventsTheStart(string name, string value)
    {
        _fixture.Configuration[name] = value;

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _fixture.Run());

        Assert.Contains(name, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UnreadableSettingsAreAFaultAndDoNotOpenHttp()
    {
        _fixture.RunWithHttps();
        string file = Directory.GetFiles(_fixture.HttpsDirectory).Single(path => !File.ReadAllText(path).Contains("CERTIFICATE", StringComparison.Ordinal));
        File.WriteAllText(file, "{");

        _fixture.Run();
        Assert.Equal((HttpsState.Faulted, HttpsRestart.None), (_fixture.Status.State, _fixture.Status.Restart));
        Assert.Null(_fixture.Server.Access.Current);

        Assert.Equal(HttpsResult.Done, _fixture.Server.TurnOn(new HttpsInput(5001)));
        Assert.Equal(HttpsRestart.ByHand, _fixture.Status.Restart);
        Assert.Equal(HttpsState.Running, _fixture.Run().Status.State);
    }

    [Theory]
    [InlineData(FeedbackAccess.ReadOnly)]
    [InlineData(FeedbackAccess.Proxy)]
    [InlineData(FeedbackAccess.Container)]
    public async Task OnlyTheServerPcMayChangeAnything(FeedbackAccess access)
    {
        _fixture.RunWithHttps();
        HttpsStatus before = _fixture.Status;
        byte[] root = _fixture.Server.RootCertificate!.RawData;
        HttpsManager manager = new(_fixture.Server, new HttpsFixture.FixedAccess(access), _fixture.Log);

        Assert.Equal(HttpsResult.Forbidden, await manager.TurnOn(new HttpsInput(0)));
        Assert.Equal(HttpsResult.Forbidden, await manager.TurnOff());
        Assert.Equal(HttpsResult.Forbidden, await manager.SetAllowHttp(false));
        Assert.Equal(HttpsResult.Forbidden, await manager.CreateRootCertificate());

        Assert.Equal(before, _fixture.Status);
        Assert.Equal(root, _fixture.Server.RootCertificate!.RawData);
        Assert.Equal(HttpsResult.Done, await new HttpsManager(_fixture.Server, new HttpsFixture.FixedAccess(FeedbackAccess.ServerPc), _fixture.Log).SetAllowHttp(false));
    }

    private void WriteSettings()
    {
        _fixture.CanRestart = false;
        _fixture.RunWithHttps();
        _fixture.CanRestart = true;
    }
}
