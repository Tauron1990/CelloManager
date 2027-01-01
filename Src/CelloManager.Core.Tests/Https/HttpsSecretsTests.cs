// ReSharper disable All

using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using CelloManager.Core.Logic.Https;
using ColloManager.Services.Logic.Https;
using Xunit;

namespace CelloManager.Core.Tests.Https;

/// <summary>Private keys and passwords stay on the server and are readable only for its user.</summary>
public sealed class HttpsSecretsTests : IDisposable
{
    private const string Password = "streng-geheim-4711";

    private readonly HttpsFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Fact]
    public void PasswordAppearsInNoTextOfTheProgram()
    {
        using X509Certificate2 own = TestCertificate.Create(HttpsFixture.Computer, HttpsFixture.Start.AddDays(100));
        string file = _fixture.AddPfx("eigenes.pfx", own, "anderes");
        HttpsInput input = new(5001, file, null, Password);
        _fixture.Run();

        HttpsResult rejected = _fixture.Server.TurnOn(input);
        TestCertificate.WritePfx(file, own, Password);
        Assert.Equal(HttpsResult.Done, _fixture.Server.TurnOn(input));
        _fixture.Run();
        File.WriteAllText(file, "beschädigt");
        _fixture.Pass(TimeSpan.FromSeconds(30));

        string[] texts = [input.ToString(), rejected.ToString(), _fixture.Status.ToString(), new StoredHttpsSettings(true, Password: Password).ToString(), .. _fixture.Log.Entries.Select(entry => entry.Text)];
        Assert.All(texts, text => Assert.DoesNotContain(Password, text, StringComparison.Ordinal));
        Assert.True(_fixture.Status.Settings.HasPassword);
        Assert.NotEmpty(_fixture.Log.Entries);
    }

    /// <summary>Windows cannot use a key that exists only in memory. A new name for every start would leave keys behind, because closing the window ends the server at once.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void KeyForWindowsHasAFixedNameAndIsRemovedAtTheEnd()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows stores the key for the handshake.");
        string folder = _fixture.HttpsDirectory;
        TlsKeyStore ended = new(folder);
        using X509Certificate2 first = TestCertificate.Create("localhost", HttpsFixture.Start);
        using X509Certificate2 second = TestCertificate.Create("localhost", HttpsFixture.Start, isRsa: true);
        using X509Certificate2 prepared = ended.Prepare(first);
        using X509Certificate2 next = ended.Prepare(second);
        Assert.Equal((first.Thumbprint, second.Thumbprint), (prepared.Thumbprint, next.Thumbprint));
        Assert.All(ended.KeyNames, name => Assert.True(CngKey.Exists(name)));
        using (CngKey key = CngKey.Open(ended.KeyNames[0])) Assert.Equal(CngExportPolicies.None, key.ExportPolicy);

        // The first store was not disposed, as if the window had been closed.
        TlsKeyStore restarted = new(folder);
        Assert.Equal(ended.KeyNames, restarted.KeyNames);
        Assert.Equal(2, restarted.KeyNames.Count);
        using TlsKeyStore other = new(folder + "2");
        Assert.Empty(other.KeyNames.Intersect(restarted.KeyNames, StringComparer.Ordinal));
        restarted.Dispose();

        Assert.All(ended.KeyNames, name => Assert.False(CngKey.Exists(name)));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void OnWindowsOnlyTheUserAndAdministratorsCanReadTheFiles()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Checks the permissions of Windows.");
        _fixture.RunWithHttps();
        // As after copying the folder back from a backup.
        GrantToEveryone(_fixture.HttpsDirectory);

        _fixture.Run();

        string[] allowed = [WindowsIdentity.GetCurrent().User!.Value, new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null).Value, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null).Value];
        FileSystemSecurity[] items = [new DirectoryInfo(_fixture.HttpsDirectory).GetAccessControl(), .. Directory.GetFiles(_fixture.HttpsDirectory).Select(file => new FileInfo(file).GetAccessControl())];
        Assert.InRange(items.Length, 4, 10);
        Assert.All(items, item => Assert.All(item.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>(), rule => Assert.Contains(rule.IdentityReference.Value, allowed)));
        Assert.Equal(HttpsState.Running, _fixture.Status.State);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void OnLinuxOnlyTheUserCanReadTheFiles()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Checks the permissions of Linux.");
        _fixture.RunWithHttps();
        foreach (string file in Directory.GetFiles(_fixture.HttpsDirectory)) File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);

        _fixture.Run();

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(_fixture.HttpsDirectory));
        Assert.All(Directory.GetFiles(_fixture.HttpsDirectory), file => Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file)));
    }

    [SupportedOSPlatform("windows")]
    private static void GrantToEveryone(string folder)
    {
        DirectoryInfo directory = new(folder);
        DirectorySecurity security = directory.GetAccessControl();
        security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        directory.SetAccessControl(security);
        foreach (FileInfo file in directory.GetFiles())
        {
            FileSecurity own = file.GetAccessControl();
            own.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.Read, AccessControlType.Allow));
            file.SetAccessControl(own);
        }
    }
}
