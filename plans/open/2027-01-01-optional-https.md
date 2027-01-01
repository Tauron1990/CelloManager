# Optional HTTPS

- **Status:** `ready`
- **Recommended implementer:** `Opus`, because the change creates certificates and private keys, decides who may still connect over HTTP and runs concurrently with open connections; a plausible mistake there passes a superficial check, so the implementer must judge security and locking itself although the risky parts are given as tested code.
- **Goal:** The operator can turn on HTTPS in the options or in the configuration, with a certificate created by CelloManager or an own file. HTTP stays and can be closed for other computers. Without the setting nothing changes.
- **Specification:** [docs/features/https.md](../../docs/features/https.md) R1 to R28 and all failure and boundary cases; [docs/features/server-operation.md](../../docs/features/server-operation.md) R19; [docs/features/app-layout.md](../../docs/features/app-layout.md) R13

## Acceptance criteria

`Contract`, `Authority`, `Generated`, `Own`, `Settings`, `Secrets`, `Connection`, `Access`, `Api`, `Events`, `Panel` and `Tabs` stand for the test classes under "Acceptance tests".

| Requirement | Criterion | Check |
| --- | --- | --- |
| R1, server-operation R19 | HTTPS is off until somebody turns it on; then everything is as before | Contract `WithoutSettings...`; Generated `WithoutSettings...`; Connection `TurnedOff...`; Access `WithoutClosing...`; all existing tests |
| R2 | Every function works over HTTP too | Existing tests; Access `WithoutClosing...`; UI check 1 |
| R3 | HTTPS runs beside HTTP on its own port, 5001 by default, reachable from where HTTP is; no redirect, no HSTS | Connection `TurnedOn...`, `HttpsIsReachable...`, `OtherWays...`, `AddressesFromTheKestrel...` |
| R4 | The same protection: host names, foreign websites including the circuit, recognition of the server PC | Connection `CircuitOpens...`, `OtherProtectionRules...`; Access `UnknownHostName...`; Api `ChangesFromElsewhere...` |
| R5 | A problem never prevents the start and never leads to the withdrawal of an update; HTTP stays on the server PC | Connection `OccupiedPort...`, `PortOfHttp...`, `UnusableCertificate...`; Own `UnusableFileAtTheStart...`; Access `OnlyTheServerPc...` |
| R6 | Root for 10 years, server certificate for 90 days, for `localhost`, the computer name, `<name>.local`, `TrustedHosts` and the private addresses | Authority `RootIsValid...`, `ServerIsTrusted...`; Generated `CertificateIsCreated...` |
| R7 | The root can only confirm these names and private addresses | Authority `StolenRoot...`, `RootKnows...` |
| R8 | Renewal 30 days before the end and for a new address, without a restart | Generated `RenewalThirtyDays...`, `NewPrivateAddress...` |
| R9 | Names that the root does not cover are shown, the others keep working | Generated `UncoveredNames...`; Panel `UncoveredNames...` |
| R10 | A new root only after a question that says that all PCs must be set up again | Generated `NewRoot...`; Connection `NewRootCertificate...`; Panel `TurningOffAndANewRoot...` |
| R11 | Download without private key in the tab and on the notice page; fingerprint and guide | Access `RootCertificateIsAFile...`, `BrowserReceives...`; Panel `ColleaguesSee...`; UI check 3 |
| R12 | PFX or P12, also with a password, or PEM with a key file | Own `EveryKind...`, `KeyFileWithout...`; Panel `OwnFile...` |
| R13 | The file is checked before it is stored; the reason stands at the field; another computer name is only a hint | Own `UnusableFileChangesNothing...`, `ForeignComputerName...`; Panel `OwnFile...`, `UncoveredNames...` |
| R14 | A replaced file is used within a minute; an unusable one keeps the previous certificate until the restart | Own `ReplacedFile...`, `UnusableReplacement...`; interval of `HttpsService` (diff review) |
| R15 | Notice on every page from 30 days before the end; an expired certificate stays in use | Own `EndIsAnnounced...`; Generated `ExpiringRoot...`, `FailedRenewal...`; Panel `ExpiryIsAnnounced...` |
| R16 | The switch is on at first, can be turned off only while HTTPS is running, acts at once and can always be turned on again | Settings `HttpCanOnlyBeClosed...`; Connection `ClosingHttp...`; Panel `ClosingHttp...`, `FaultIsNamed...` |
| R17 | Closed: other computers and proxies get only the notice page, the root certificate and `/health` | Access `EverythingElse...`, `HealthAndRoot...`, `OnlyTheServerPc...`, `CircuitOfAnother...` |
| R18 | The notice page has the new address, root and guide, and no data | Access `BrowserReceives...`, `PageWorksBelow...`, `OwnFileHas...` |
| R19 | Faulted HTTPS keeps HTTP closed; the page says where to fix it | Settings `FaultKeeps...`, `UnreadableSettings...`; Access `FaultIsNamed...` |
| R20 | Turning HTTPS off opens HTTP for all; the question says so | Settings `TurningHttpsOff...`; Panel `TurningOff...` |
| R21 | On, off and port need a restart: by itself with the start script, otherwise by hand; everything else acts at once | Settings `WithoutTheStartScript...`, `StartedByTheScript...`, `RunningBackgroundWork...`, `AnotherCertificate...`; Panel `TurningOn...`, `WaitingForTheRestart...`; UI check 5 |
| R22 | Six settings in the configuration | Settings `ConfigurationReplaces...`, `InvalidConfiguration...`; Connection, every test |
| R23 | One of them is enough: only they apply, the tab is locked and says why, the stored ones stay | Settings `ConfigurationReplaces...`; Panel `ConfigurationLocks...` |
| R24 | Certificates and settings lie in the data folder | Generated `CertificateIsCreated...`, `DeletedFolder...` |
| R25 | Keys and passwords never reach a browser or the log; only the user and administrators can read them | Secrets, all tests; Contract `TextOfTheInput...`; Access `RootCertificateIsAFile...` |
| R26 | The server rejects changes from elsewhere; in a container only the configuration counts | Settings `OnlyTheServerPc...`; Api `ChangesFromElsewhere...`; Panel `ContainerPoints...`, `FailedRequest...` |
| R27 | `README.md` (`LIESMICH.txt`) describes everything | Review of step 9 |
| R28 | After a warning that was clicked away everything works, including live events and the circuit | Connection `CircuitOpens...`, `LiveEvents...`; UI check 2 |
| app-layout R13 | The tab "HTTPS" stands before "Aktualisierung" | Tabs |
| Invalid value in the configuration | The server does not start and names the setting | Settings `InvalidConfiguration...`; Connection `InvalidConfiguration...` |
| Root missing or damaged | Never replaced silently; the tab offers a new one; deleting the folder helps | Generated `MissingOrDamaged...`, `RootDamaged...`, `DeletedFolder...` |
| Two browsers on the server PC | The last one wins, both show the same state | Api `ServerPcChanges...`; Events; Panel `InputSurvives...` |

## Scope

Paths are relative to `Src`. `Services` is `ColloManager.Services`, `Core` is `CelloManager.Core`, `UI` is `CelloManager.UI`, `Host` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting`, `Client` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`.

- **Implement the stubs:** in `Services/Logic/Https/` `HttpsGuide.cs` (only `FormatFingerprint`), `HttpsInput.cs`; in `Core/Logic/Https/` `CertificateAuthority.cs`, `HttpAccess.cs`, `HttpsFiles.cs`, `HttpsManager.cs`, `HttpsServer.cs`, `HttpsStart.cs`, `StoredHttpsSettings.cs`, `TlsCertificate.cs`, `TlsKeyStore.cs`; `Host/Services/HttpsEndpoint.cs`; in `Client/Core/` `HttpsManagerApi.cs`, `EventApi.cs`. Remove the `#pragma warning disable CS9113` pairs of the stubs.
- **Modify:** `Services/SerializerContext.cs`; `Core/Logic/Databases/DatabaseCareManager.cs`; `Host/Program.cs`, in `Host/Services/` `CrossSiteProtectionMiddleware.cs`, `EventsApiHelper.cs`, `TrustedHosts.cs`; in `Client/Core/` `ClientCoreConfig.cs`, `IEventApiConnection.cs`; `UI/CelloManagerUI.cs`, `UI/_Imports.razor`, `UI/Layout/MainLayout.razor`, `UI/Pages/Options.razor`, `UI/ViewModels/OptionsViewModel.cs`; the documents of step 9
- **Create:** in `Core/Logic/Https/` `CertificateLoader.cs`, `HttpsException.cs`, `HttpsModule.cs`, `HttpsService.cs`, `LoadedCertificate.cs`, `PrivateNetworks.cs`, `ServerCertificate.cs`; in `Host/Services/` `HttpAccessMiddleware.cs`, `HttpsListenerFactory.cs`, `HttpsManagerApi.cs`, `HttpsNoticePage.cs`; in `UI/ViewModels/Https/` `HttpsNoticeViewModel.cs`, `HttpsQuestion.cs`, `HttpsTexts.cs`, `HttpsViewModel.cs`; in `UI/Components/Https/` `HttpsForm.razor`, `HttpsNotice.razor`, `HttpsPanel.razor`, `HttpsSetup.razor`
- **Already complete in the commit of the tests:** all other types in `Services/Logic/Https`, `SsEventNames`, `BackgroundWorkKind.Restart`, `HttpsEnvironment`, `CertificateExtensions`, `IHttpsManagerApi`, the member in `IEventApi`.
- **Unchanged:** the start scripts and their number, packages, databases and migrations, `launchSettings.json`, `appsettings.json`, `FeedbackAccessMiddleware`, `ClientApplication`, the specifications.
- **Out of scope:** everything under "Abgrenzung" in the specification.

## Decisions, facts and assumptions

Tested with throwaway programs and a complete trial implementation on Windows 11 and in WSL (Ubuntu), .NET 11:

- **Name constraints (R7).** Windows and OpenSSL 3.5 and 4.1 accept a root with critical name constraints and reject public names and addresses, wildcards and other purposes. A kind of name that the constraints do not mention stays unrestricted, so names *and* addresses must be listed. Windows checks the CN of a certificate without any DNS name as if it were one, so the server certificate always contains DNS names.
- **Key loading (R25).** Schannel cannot use an ephemeral key; the handshake fails. `DefaultKeySet` writes a key file with a random name that stays behind when the window is closed, because that kills the process. A named CNG key that is overwritten at every start works for P-256, P-384 and RSA, cannot be exported and leaves at most two keys per data folder. Linux uses the key in memory.
- **Kestrel.** `UseUrls` with `ConfigureEndpointDefaults` keeps `--urls`, the launch profile, `HTTP_PORTS` and the test hosts unchanged. `Listen` would replace them. `Kestrel:Endpoints` replaces every other address, so HTTPS is added there if it is used. A certificate that is missing fails only the handshake, not the start.
- **Occupied port (R5).** A failed binding ends the start, so an own `IConnectionListenerFactory` handles the HTTPS port and returns a listener that accepts nothing.
- **WebSockets.** With HTTP/2 a circuit starts with `CONNECT`; the check of the framework already rejects foreign origins there. With HTTP/1.1 only the authority was compared, so `http://host:5001` was accepted for `https://host:5001`; only this check must be extended.
- **R28.** In Chromium, after the warning was clicked away, the circuit over `wss`, the WebAssembly client over HTTP/2, the live events and the download worked; only the service worker was refused.
- Restart with exit code 10 exists already (`IServerRestart`, `ServerRestart.ExitCode` in `Program.cs`).

Only read, not tested: Edge and Chrome enforce the constraints of locally trusted roots since version 112 and Firefox checks them as well. On Windows, `SslStreamCertificateContext.Create` adds intermediate certificates that are missing to the store for intermediates of the user; they do not become trusted by that. The product uses it only for an own file that contains intermediates, and no test does. The setup of Firefox, Linux and Android in step 9 comes from general knowledge and was not tried.

Decisions:

- **Storage.** `Https` in the data folder holds `root.pem`, `server.pem` (certificate and PKCS#8 key) and `settings.json`. Windows: only the user, administrators and SYSTEM, without inheritance; Linux: 700 and 600. The permissions are set before the first secret is written and again at every start.
- **No silent replacement.** A root is created only if neither `root.pem` nor `server.pem` exists. A root that is damaged at the start is a fault; if that happens while running, the current certificate stays with a problem text. A damaged `server.pem` is simply created again.
- **Renewal** 30 days before the end, if a new certificate would be valid longer, and for a name or private address that is missing. A lost address changes nothing. A clock that was wrong when the certificate was created is corrected as well.
- **Own file.** Every 30 seconds the content hash is compared. An unusable or expired replacement keeps the current certificate. The same problem is logged only once, as an error if HTTPS is faulted, otherwise as a warning.
- **`AllowHttp`** is ignored while HTTPS is off and returns to true when HTTPS is turned off. Unreadable stored settings count as "on, HTTP closed" and are a fault, because nobody knows what was set.
- **Configuration.** If one of the six keys exists, even blank, only the configuration counts. A blank `Enabled`, `Port` or `AllowHttp` is invalid; blank texts count as not given. A new root can still be created on the server PC.
- **Restart** one second after the answer, so that browsers receive the state. It holds `BackgroundWorkKind.Restart` and is rejected while an update or the care of the databases is running.
- **Access in the user interface** comes from the existing `IFeedbackManager.GetAccess`; the contract needs no member of its own.
- **Notice page:** status 403, `no-store`, no script, no external file. It names the requested host if the certificate covers it, otherwise the first covered name of the server.
- **Assumptions:** an invalid value in the configuration prevents the start as the specification demands, even during the first start after an update, which then goes back to the previous version. For a second computer with a TLS proxy in front of HTTP, closing HTTP also closes the proxy (R17); it has to use the HTTPS port.
- There are no blockers.

## Rules for this task

- Never open the real databases (`%APPDATA%\Tauron\CelloManager`, `%LOCALAPPDATA%\Tauron\CelloManager`). The implementer does not need to start the host. Tests use disposable folders through `IsolatedHostFactory` and `HttpsFixture`.
- Never add a certificate to a certificate store, not even for the current user. Never pass intermediate certificates to `SslStreamCertificateContext` in a test on Windows.
- Never write a key or password to the log, an exception text, a status, a response or the repository. Log only the type of an unexpected exception.
- CelloManager may be running and lock the `bin` folder of the host. Never stop it; stop and report instead.
- No HTTPS redirection, no HSTS, no `Secure`-only cookies and no feature that needs HTTPS. Without HTTPS settings the behavior must not change in any way.
- `GET` endpoints never change state.
- Everything in `CelloManager.UI` must work on the server and in WebAssembly: no static or singleton state, every stream of a manager through `ObserveOnUserInterface()`, `ConfigureAwait(true)` in view models, no local time of the server.
- MVVM: checks and derived values in the view model, commands through `CommandHelper`. A command that calls the server catches every exception and sends it to `ErrorDispatcher`.
- Flare parameters: only those that already occur in the repository, in `.claude/skills/flare-blazor/references/api.md` or in this plan. Unknown ones are ignored without an error.
- Identifiers and comments in English, visible texts in German and exactly as given here, functions under 40 lines, constructor injection, file-scoped namespaces, nullable enabled.
- Do not commit, push, merge or move this plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/optional-https`; **base branch:** `develop`
- **Commit:** `d3c63db712bcd858e0d4380b306622e96c94a911`
- **Protected files:** all files of the four test projects, in particular
  - `Src/ColloManager.Services.Tests/HttpsContractTests.cs` (Contract)
  - `Src/CelloManager.Core.Tests/Https/`: `CertificateAuthorityTests.cs` (Authority), `GeneratedCertificateTests.cs` (Generated), `OwnCertificateTests.cs` (Own), `HttpsSettingsTests.cs` (Settings), `HttpsSecretsTests.cs` (Secrets), `HttpsFixture.cs`, `TestCertificate.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/`: `HttpsConnectionTests.cs` (Connection), `HttpAccessTests.cs` (Access), `HttpsManagerApiTests.cs` (Api), `EventReconnectTests.cs` (Events), `HttpsHost.cs`
  - `Src/CelloManager.UI.Tests/`: `HttpsPanelTests.cs` (Panel), `OptionsTabsTests.cs` (Tabs), `FakeHttpsManager.cs`, the test contexts
- **Command:** `dotnet test --project <project>`, or for one class `dotnet run --project <project> -- -class "*HttpsPanelTests"`. Run the projects one after the other.

| Project | Before the tests | Now | Why they fail | After the implementation |
| --- | --- | --- | --- | --- |
| `Src/ColloManager.Services.Tests` | 267 passed | 272, 4 failed | `NotImplementedException`; types not registered; password in the text | 272 passed |
| `Src/CelloManager.Core.Tests` | 646, 639 passed, 7 skipped | 738, 91 failed, 8 skipped | `NotImplementedException`, also where another exception is expected; text for the restart missing | 730 passed, 8 skipped |
| `Src/CelloManager.UI.Tests` | 534 passed | 553, 20 failed | Tab "HTTPS" and notice not found | 553 passed |
| `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests` | 390 passed | 456, 62 failed | No HTTPS port; `HttpsServer` not registered; 404 or 200 instead of the expected status; `NotImplementedException` | 456 passed |

- Three tests that existed before now fail on purpose: `OptionsTabsTests.UpdateIsDirectlyBeforeTheMessages` expects "HTTPS" in the list of tabs, and `EventReconnectTests.Reconnect_SubscribesEveryStreamExactlyOnce` and `FailedAttempts_ContinueWithGrowingDelaysAndAreReportedOnce` one more stream.
- Already passing as regression guards: Contract `WithoutSettings...`, Access `UnknownHostName...` and `WithoutClosing...`, the cases of Api `ChangesAreNoPlainGetRequests`.
- Skipped on Windows: Secrets `OnLinuxOnly...`, and seven tests that were skipped before. On Linux the Windows cases are skipped instead.
- The planner made all tests pass with a trial implementation in a temporary worktree, which has been removed. The classes with HTTPS also passed in WSL. The numbers after each step come from replaying the steps in this order.

## Preflight

1. `git branch --show-current` prints `task/optional-https`.
2. `git status --short` prints nothing.
3. `git diff d3c63db712bcd858e0d4380b306622e96c94a911 -- Src` prints nothing.
4. `dotnet build CelloManager.slnx` succeeds, and the four test commands give the numbers in column "Now".

## Steps

### [ ] Step 1: Complete the contracts

- **Files:** `Services/SerializerContext.cs`, `Services/Logic/Https/HttpsInput.cs`, `Services/Logic/Https/HttpsGuide.cs` (modify)
- **Change:**
  - `SerializerContext`: register `HttpsStatus`, `HttpsInput` and `HttpsResult`.
  - `HttpsInput`: override `ToString` with a text that contains only the port and the certificate file. The generated one contains the password.
  - `HttpsGuide.FormatFingerprint`: groups the digits in pairs with `:`.
- **Run:** `dotnet test --project Src/ColloManager.Services.Tests`
- **Expected:** 272 passed

### [ ] Step 2: Certificates and keys

- **Files:** in `Core/Logic/Https/` `PrivateNetworks.cs`, `HttpsException.cs` (create); `CertificateAuthority.cs`, `TlsKeyStore.cs` (modify)
- **Read first:** `HttpsField`, `CertificateExtensions`; `CertificateAuthorityTests.cs`, `HttpsSecretsTests.cs`
- **Change:**
  - `public static class PrivateNetworks`: `ImmutableArray<IPNetwork> All` with `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `169.254.0.0/16`, `127.0.0.0/8`, `fc00::/7`, `fe80::/10`, `::1/128`; `bool Contains(IPAddress)`; `IReadOnlyList<IPAddress> GetOwnAddresses()` with the unicast addresses of all network interfaces that are up, each without its scope (create it again from its bytes).
  - `public sealed class HttpsException(string message, HttpsField field = HttpsField.None, Exception? innerException = null) : Exception` with `HttpsField Field`. Its message is meant for the user.
  - `CertificateAuthority.NormalizeNames`: applies a new `public static string? ToAscii(string name)` and drops nulls and duplicates (ignoring case). `ToAscii` returns null for IP addresses, converts other than ASCII names with `IdnMapping`, and returns null if that fails (`ArgumentException`) or the result is empty or contains something else than letters, digits, `-`, `_` and `.`.
  - `CreateRoot`: ECDSA P-256 with SHA-256, subject CN `CelloManager Stammzertifikat {computerName}` through `X500DistinguishedNameBuilder` (a name may contain special characters), valid from one day before `now` for 10 years. Extensions: CA with path length 0 (critical), key usage `KeyCertSign | CrlSign` (critical), purpose server authentication `1.3.6.1.5.5.7.3.1`, subject key identifier, name constraints (critical).
  - `CreateServer`: new P-256 key, subject `CN=CelloManager`, all names and addresses as alternative names, no CA (critical), `DigitalSignature` (critical), purpose server authentication, authority key identifier of the root. Valid from the later of `now` minus one day and the start of the root until the new `GetServerEnd(root, now)`: 90 days, at most until the end of the root. Returns it with its private key.
  - `Covers`: reads the DNS names of the constraints; a name is covered if it equals one of them or ends with `.` and one of them, ignoring case. False without the extension.
  - `TlsKeyStore`: `KeyNames` are `CelloManager.Https.{id}.A` and `.B`; `id` is the first 16 hexadecimal digits of the SHA-256 of the full path of the folder in upper case. `Prepare` returns the given certificate on other systems; on Windows it stores the key alternately under the two names. `Dispose` deletes both on Windows and ignores a `CryptographicException`.
- **Critical code**, `CertificateAuthority` (`DnsName` and `IpAddress` are context-specific tags 2 and 7, `PermittedSubtrees` is 0, the OID of the constraints is `2.5.29.30`):
  ```csharp
  private static byte[] EncodeConstraints(IEnumerable<string> names)
  {
      AsnWriter writer = new(AsnEncodingRules.DER);
      using (writer.PushSequence())
      using (writer.PushSequence(PermittedSubtrees))
      {
          foreach (string name in names)
          {
              using (writer.PushSequence()) writer.WriteCharacterString(UniversalTagNumber.IA5String, name, DnsName);
          }

          foreach (IPNetwork network in PrivateNetworks.All)
          {
              using (writer.PushSequence()) writer.WriteOctetString([.. network.BaseAddress.GetAddressBytes(), .. GetMask(network)], IpAddress);
          }
      }

      return writer.Encode();
  }

  // In CreateServer: a serial number must be positive.
  byte[] serial = RandomNumberGenerator.GetBytes(16);
  serial[0] &= 0x7F;
  ```
  `TlsKeyStore`, on Windows only (`[SupportedOSPlatform("windows")]`):
  ```csharp
  private static X509Certificate2 Store(X509Certificate2 certificate, string name)
  {
      using RSA? rsa = certificate.GetRSAPrivateKey();
      using ECDsa? ecdsa = certificate.GetECDsaPrivateKey();
      byte[] data = ((AsymmetricAlgorithm?)rsa ?? ecdsa ?? throw new HttpsException("Die Art des privaten Schlüssels wird nicht unterstützt. Möglich sind RSA und ECDSA.")).ExportPkcs8PrivateKey();
      try
      {
          using CngKey temporary = CngKey.Import(data, CngKeyBlobFormat.Pkcs8PrivateBlob);
          temporary.SetProperty(new CngProperty("Export Policy", BitConverter.GetBytes((int)CngExportPolicies.AllowPlaintextExport), CngPropertyOptions.None));
          CngKeyBlobFormat format = rsa is null ? CngKeyBlobFormat.EccPrivateBlob : new CngKeyBlobFormat("RSAPRIVATEBLOB");
          CngKeyCreationParameters parameters = new()
                                                {
                                                    KeyCreationOptions = CngKeyCreationOptions.OverwriteExistingKey,
                                                    ExportPolicy = CngExportPolicies.None,
                                                    Parameters = { new CngProperty(format.Format, temporary.Export(format), CngPropertyOptions.None) },
                                                };
          using CngKey key = CngKey.Create(rsa is null ? temporary.Algorithm : CngAlgorithm.Rsa, name, parameters);
          return Combine(certificate, key, rsa is not null);
      }
      finally
      {
          CryptographicOperations.ZeroMemory(data);
      }
  }
  ```
  `Combine` loads the public part with `X509CertificateLoader.LoadCertificate(certificate.RawData)` and calls `CopyWithPrivateKey` with an `RSACng` or `ECDsaCng` of the key.
- **Do not:** use `X509KeyStorageFlags.EphemeralKeySet` for the connections (the handshake fails) or `DefaultKeySet` (leaves key files behind); add a certificate to a store.
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** 69 failed, 8 skipped. `CertificateAuthorityTests` and Secrets `KeyForWindows...` pass.

### [ ] Step 3: Settings, files and own certificates

- **Files:** in `Core/Logic/Https/` `ServerCertificate.cs` (create); `StoredHttpsSettings.cs`, `HttpsFiles.cs`, `HttpsStart.cs`, `TlsCertificate.cs` (modify)
- **Read first:** `HttpsSettings`, `HttpsException`, `CelloManager.Core.Logic.Updates.FileRetry`; `OwnCertificateTests.cs`, `HttpsSettingsTests.cs`
- **Change:**
  - `StoredHttpsSettings`: `WithoutPassword()` with `HasPassword` for a password that is not empty; `ToString()` is that of `WithoutPassword()`.
  - `TlsCertificate.Create(X509Certificate2 certificate, X509Certificate2Collection intermediates)`: removes self-signed ones; `Chain` is null if none is left, otherwise `SslStreamCertificateContext.Create(certificate, chain, true)`.
  - `HttpsFiles`: `const FolderName = "Https"`, `Folder`, `bool HasCertificates` (root or server file exists), `StoredHttpsSettings? ReadSettings()`, `WriteSettings`, `X509Certificate2? ReadRoot()`, `X509Certificate2? ReadServer(X509Certificate2 root)`, `WriteRoot`, `WriteServer`, `Protect()`.
    - `ReadSettings` returns null without a file. It throws `HttpsException` with `Die gespeicherten Einstellungen sind nicht lesbar. Bitte HTTPS neu einschalten oder ausschalten.` and without an inner exception if the file is unreadable, no JSON, or its port lies outside 1 to 65535.
    - `ReadRoot` returns null without a file and throws `Das Stammzertifikat ist beschädigt.` if certificate or key cannot be read or it is no CA.
    - `ReadServer` returns null if the file is missing, damaged or not signed by the root: `X509Chain` with `CustomRootTrust`, `NoCheck`, `DisableCertificateDownloads` and `IgnoreNotTimeValid`.
    - Every write creates the folder, calls `Protect`, writes `<file>.tmp` (on other systems with `UnixCreateMode` 600 at its creation), flushes it to the disk and replaces the file with `File.Move` inside `FileRetry.Run`.
    - `Protect` does nothing without the folder. Linux: 700 for the folder, 600 for each file. Windows: see the critical code.
  - `HttpsStart.Read`: section `Https` with the keys `Enabled`, `Port`, `CertificateFile`, `KeyFile`, `Password`, `AllowHttp`. If one of them is not null, only the configuration counts (`IsFixed`). Switches accept what `bool.TryParse` accepts, the port only digits from 1 to 65535; otherwise `InvalidOperationException` with `Die Einstellung „Https:{name}“ hat den ungültigen Wert „{value}“. Erlaubt sind true und false.` or `... Erlaubt sind Zahlen von 1 bis 65535.` Otherwise the stored settings or the defaults. If they are unreadable: enabled, HTTP not allowed, default port, the message as `Problem`.
  - `public sealed record ServerCertificate(X509Certificate2 Certificate, X509Certificate2Collection Intermediates)` with an exportable key in memory:
    - `static string GetFingerprint(StoredHttpsSettings)`: SHA-256 of both files; an `IOException` or `UnauthorizedAccessException` gives the name of its type instead, a missing path an empty text.
    - `static ServerCertificate Read(StoredHttpsSettings)`: decides by the content: PEM if the text contains `-----BEGIN `, otherwise PFX with `X509CertificateLoader.LoadPkcs12Collection` and `EphemeralKeySet | Exportable`. The first certificate of a PEM file is that of the server, in a PFX the first with a private key; the others are intermediates. Throws `HttpsException` as follows, never with a cause from reading keys:

| Case | Text | Field |
| --- | --- | --- |
| File missing | `Die Datei „{path}“ gibt es auf dem Server-PC nicht.` | its own |
| Not readable or invalid path | `Die Datei „{path}“ lässt sich nicht lesen.` | its own |
| Larger than 1 MB | `Die Datei ist zu groß und kein Zertifikat.` | its own |
| No certificate in it | `Die Datei enthält kein lesbares Zertifikat.` | `CertificateFile` |
| PFX, wrong password (`HResult` `0x80070056`), none given | `Die Datei braucht ein Passwort.` | `Password` |
| The same, with a password | `Das Passwort ist falsch.` | `Password` |
| PFX without private key | `Die Datei enthält keinen privaten Schlüssel.` | `CertificateFile` |
| PEM without key and no key file | `Die Datei enthält keinen privaten Schlüssel. Bitte auch die Schlüsseldatei angeben.` | `CertificateFile` |
| Key file without a key | `Die Schlüsseldatei enthält keinen privaten Schlüssel.` | `KeyFile` |
| Encrypted key, no password | `Der private Schlüssel braucht ein Passwort.` | `Password` |
| Encrypted key fails | `Das Passwort ist falsch, oder der private Schlüssel passt nicht zum Zertifikat.` | `Password` |
| Other key fails | `Der private Schlüssel ist nicht lesbar oder passt nicht zum Zertifikat.` | `KeyFile` |
| Has purposes, but neither server authentication nor any purpose (`2.5.29.37.0`) | `Das Zertifikat ist nicht für einen Server bestimmt.` | `CertificateFile` |

- **Critical code**, `HttpsFiles`:
  ```csharp
  private void ProtectOnWindows()
  {
      using WindowsIdentity user = WindowsIdentity.GetCurrent();
      DirectorySecurity security = new();
      security.SetAccessRuleProtection(true, false);
      foreach (SecurityIdentifier account in new[] { user.User!, new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null) })
      {
          security.AddAccessRule(new FileSystemAccessRule(account, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
      }

      new DirectoryInfo(Folder).SetAccessControl(security);
      foreach (FileInfo file in new DirectoryInfo(Folder).GetFiles())
      {
          // Without own rules, only those of the folder apply.
          FileSecurity inherited = new();
          inherited.SetAccessRuleProtection(false, false);
          file.SetAccessControl(inherited);
      }
  }
  ```
- **Do not:** reject an expired certificate in `ServerCertificate.Read`; an expired one stays in use (R15).
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** 61 failed, 8 skipped. Settings `InvalidConfiguration...` passes as well. The remaining ones need `HttpsServer`, and `DatabaseCompactionTests.OtherBackgroundWorkIsNamedAsTheReason` its text from step 4.

### [ ] Step 4: The running state

- **Files:** in `Core/Logic/Https/` `LoadedCertificate.cs`, `CertificateLoader.cs` (create), `HttpAccess.cs`, `HttpsServer.cs`, `HttpsManager.cs` (modify); `Core/Logic/Databases/DatabaseCareManager.cs` (modify)
- **Read first:** `HttpsStatus`, `HttpsEnvironment`, `BackgroundWork`, `IServerRestart`, `FeedbackManager` in `Core/Logic/Feedback`; `GeneratedCertificateTests.cs`, `HttpsSettingsTests.cs`, `HttpsFixture.cs`
- **Change:**
  - `internal sealed record LoadedCertificate(TlsCertificate Tls, HttpsCertificate Info, X509Certificate2? Root, string? Problem)`; `Root` has no private key.
  - `internal sealed class CertificateLoader(HttpsFiles files, HttpsEnvironment environment, TimeProvider timeProvider, ILogger logger) : IDisposable` owns the `TlsKeyStore`, has `static TimeSpan WarningTime` of 30 days, `LoadedCertificate Load(StoredHttpsSettings settings, bool isNew)` and `void CreateRoot()`.
    - `isNew` forgets the previous result. If loading throws an `HttpsException` and there is a previous result, it stays with `Problem` = `{message} Bis zum nächsten Neustart gilt das bisherige Zertifikat.`; without one the exception passes on.
    - Created by CelloManager: a key file without a certificate file is a fault (`Zur Schlüsseldatei fehlt die Zertifikatsdatei.`, `CertificateFile`). Creates a root only if `files.HasCertificates` is false; a missing root is `Das Stammzertifikat fehlt.` Uses the names that the root covers and the private addresses of the environment plus both loopback addresses. Renews if the certificate is missing, one of these names is missing, or it ends within `WarningTime` and a new one would end more than one day later, or its start lies in the future while that of the root does not. If the root is expired and there is no server certificate: `Das Stammzertifikat ist abgelaufen.` If the renewal fails and there is a previous certificate, that one stays with `Das Zertifikat ließ sich nicht erneuern. Bitte prüfen, ob der Ordner „{folder}“ beschreibbar ist.`
    - Own file: returns the previous result while the fingerprint is unchanged. The fingerprint is remembered before the file is read. An expired replacement of a certificate that is still valid: `Das neue Zertifikat ist abgelaufen.` `UncoveredNames` contains the computer name if the certificate is not valid for it.
    - If certificate, information and problem are equal to the previous ones, the previous objects are returned, so that equal states compare as equal. `HttpsCertificate.UncoveredNames` is compared by content. A replaced certificate is not disposed, because connections may still use it.
  - `HttpsServer` as documented in the stub. In addition `bool IsActive` and `int Port` with the values of the start. One `Lock` covers every change including the work with files. The state lives in a `BehaviorSubject<HttpsStatus>`; `Status` is `DistinctUntilChanged().ObserveOn(Scheduler.Default)`.
    - `Check` loads only if the server was started with HTTPS and `HttpsStart.Problem` is null; otherwise it only publishes. Before the first load it calls `Protect`.
    - State: `Off` if not started with HTTPS. `Faulted` with a port problem or without a certificate, otherwise `Running`. The port problem has priority over that of the certificate; before the first check the problem is `Das Zertifikat wird noch geladen.`
    - `Expiry`: the root if it ends within 30 days; otherwise the certificate if it ends within 30 days and is an own file or could not be renewed.
    - HTTP is allowed if the server was not started with HTTPS or the current settings allow it. Every change of it goes to `Access`.
    - An unexpected exception while loading: only its type is logged, the problem is `HTTPS ist unerwartet fehlgeschlagen. Einzelheiten stehen in der neuesten Datei im Ordner „Log“.`, a previous certificate stays unless the settings are new.
    - `TurnOn`: paths are trimmed of spaces and quotation marks, blank ones are null; without a certificate file, key file and password are dropped. `AllowHttp` is true when HTTPS was off. Checks in this order: port 1 to 65535 (`Bitte einen Port von 1 bis 65535 angeben.`), not a port of HTTP (`Dieser Port wird bereits für HTTP verwendet.`), full paths (`Bitte den vollständigen Pfad auf dem Server-PC angeben.`, field of the path), `ServerCertificate.Read`, not expired (`Das Zertifikat ist abgelaufen.`, `CertificateFile`).
    - `SetAllowHttp(false)` while HTTPS is not running: `HTTP lässt sich nur abschalten, während HTTPS läuft.`
    - All three are rejected if the settings are fixed (`Die Einstellungen stehen in der Konfiguration des Servers und lassen sich nur dort ändern.`) or a restart is pending (`CelloManager startet gerade neu.`).
    - A restart is needed if the switch or, while active, the port differs from the start, or if unreadable settings were replaced. If the server can restart, `BackgroundWork.TryBeginAlone(BackgroundWorkKind.Restart, ...)` comes before anything is stored; without it: `Im Hintergrund läuft gerade ein Update oder die Datenbankpflege. Bitte später erneut versuchen.` The lease is kept until the process ends, and `IServerRestart.Restart()` follows after one second of the `TimeProvider`. Otherwise `HttpsRestart.ByHand`. Settings that cannot be written release the lease: `Der Ordner „{folder}“ lässt sich nicht beschreiben.`
    - `CreateRootCertificate` is also possible with fixed settings. Rejected if there is no certificate of CelloManager in use: `HTTPS verwendet zurzeit kein Zertifikat von CelloManager.`
    - `GetAddress`: the first of requested host, names and private addresses for which the certificate is valid (`MatchesHostname` with wildcards, without the common name, other than ASCII names through `ToAscii`), never `localhost` or a loopback address; without any, the first name. IPv6 in square brackets.
  - `HttpsManager`: asks `IFeedbackAccessSource` first; unless it is the PC of the server, `HttpsResult.Forbidden` and a warning with the operation and the access. Otherwise runs the change with `Task.Run`.
  - `DatabaseCareManager.Describe`: for `BackgroundWorkKind.Restart` `CelloManager startet gerade neu. Bitte danach noch einmal versuchen.`
  - `EventId`: 15000 `HttpsProblem`, 15001 `RootCertificateCreated`, 15002 `ServerCertificateRenewed`, 15003 `HttpsSettingsChanged` (with `WithoutPassword()`), 15004 `HttpsUnexpectedFailure`, 15005 `HttpsChangeForbidden`. 15000 is written as `HTTPS: {Problem}` and only if the text changed.
- **Critical code**, `HttpAccess`:
  ```csharp
  private CancellationTokenSource? _open = new();

  /// <summary>
  ///     Returns null if HTTP is closed; otherwise a token that is canceled when it is closed. A request that received the
  ///     token just before is canceled as well, so none is missed.
  /// </summary>
  public CancellationToken? Current => Volatile.Read(ref _open)?.Token;

  public void Change(bool isAllowed)
  {
      if(isAllowed)
      {
          Interlocked.CompareExchange(ref _open, new CancellationTokenSource(), null);
          return;
      }

      // Not disposed, because requests may still hold the token.
      _ = Interlocked.Exchange(ref _open, null)?.CancelAsync();
  }
  ```
- **Do not:** dispose the source of a closed `HttpAccess` or call `Cancel()` instead of `CancelAsync()`: the callbacks would run inside the lock. Do not log the unexpected exception itself, because its text could contain a part of a file.
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** 730 passed, 8 skipped

### [ ] Step 5: Offer HTTPS

- **Files:** in `Core/Logic/Https/` `HttpsModule.cs`, `HttpsService.cs` (create); in `Host/Services/` `HttpsListenerFactory.cs` (create), `HttpsEndpoint.cs`, `TrustedHosts.cs`, `CrossSiteProtectionMiddleware.cs` (modify); `Host/Program.cs` (modify)
- **Read first:** `Program.cs`; `HttpsConnectionTests.cs`, `HttpsHost.cs`
- **Change:**
  - `HttpsModule.Config(IServiceCollection services, HttpsStart start, HttpsEnvironment environment)`: `HttpsServer` as singleton, `IHttpsManager` as scoped `HttpsManager`, `HttpsService` as hosted service.
  - `HttpsService(HttpsServer server, TimeProvider timeProvider) : BackgroundService`: `StartAsync` calls `Check` before the base method, so the certificate exists before the first connection; then `Check` every 30 seconds of the `TimeProvider` while `server.IsActive`.
  - `TrustedHosts`: `public IEnumerable<string> Names`, beginning with the computer name; move `"localhost"` behind the three computer names in the initializer. The set keeps the order of insertion because nothing is ever removed.
  - `CrossSiteProtectionMiddleware.IsForeignWebSocket`: additionally the scheme of the origin must be `https` if the request is encrypted. The other direction stays allowed, because a proxy may add the encryption.
  - `HttpsEndpoint`:
    - Addresses of HTTP in the order of the framework: the `Url` of the children of `Kestrel:Endpoints`; else `urls`; else `HTTP_PORTS` and `HTTPS_PORTS` as `http://*:{port}` and `https://*:{port}`; else `http://localhost:5000`. `BindingAddress.Parse` reads them; sockets and pipes are ignored.
    - `CreateUrls`: one `https://{host}:{port}` for each different host. Unknown names and `[::]` count as `*`. `*` replaces all others; `0.0.0.0` all IPv4 and loopback addresses; `localhost` both loopback addresses.
    - `public static string? Add(WebApplicationBuilder builder, int port)`: returns `Der Port {port} wird bereits für HTTP verwendet.` and changes nothing if that is so. Otherwise adds the addresses, the listener factory and the TLS settings, and returns null.
  - `internal sealed class HttpsListenerFactory(HttpsServer server, IOptions<SocketTransportOptions> options, ILoggerFactory loggerFactory) : IConnectionListenerFactory, IConnectionListenerFactorySelector`: delegates to a `SocketTransportFactory`; `CanBind` only for an `IPEndPoint` with `server.Port`. On failure it reports `Der Port {port} wird bereits von einem anderen Programm verwendet.` for `AddressInUseException`, otherwise `Der Port {port} lässt sich nicht verwenden. Bitte einen anderen wählen.`, and returns a listener whose `AcceptAsync` waits until `UnbindAsync` or `DisposeAsync` and then returns null.
  - `Program.cs`: keep the `TrustedHosts` object in a variable. After its registration and before the logger add the critical code. Use `HttpsServer` once after `builder.Build()` to report the port problem.
- **Critical code**, `HttpsEndpoint`:
  ```csharp
  IReadOnlyList<string> urls = CreateUrls(builder.Configuration, port);
  if(builder.Configuration.GetSection(Endpoints).GetChildren().Any())
  {
      // These replace all other addresses.
      for (int index = 0; index < urls.Count; index++) builder.Configuration[$"{Endpoints}:CelloManagerHttps{index}:Url"] = urls[index];
  }
  else
  {
      builder.WebHost.UseUrls([.. GetUrls(builder.Configuration), .. urls]);
  }

  builder.Services.AddSingleton<IConnectionListenerFactory>(provider => ActivatorUtilities.CreateInstance<HttpsListenerFactory>(provider));
  builder.Services.AddOptions<KestrelServerOptions>().Configure<HttpsServer>((options, server) => options.ConfigureEndpointDefaults(listen => Configure(listen, server, port)));
  return null;

  private static void Configure(ListenOptions listen, HttpsServer server, int port)
  {
      if(listen.IPEndPoint?.Port != port) return;

      listen.Protocols = HttpProtocols.Http1AndHttp2;
      listen.UseHttps(new TlsHandshakeCallbackOptions { OnConnection = _ => ValueTask.FromResult(CreateOptions(server.Certificate)) });
  }

  private static SslServerAuthenticationOptions CreateOptions(TlsCertificate? certificate)
      => certificate switch
      {
          null => throw new AuthenticationException("There is no usable certificate."),
          { Chain: { } chain } => new SslServerAuthenticationOptions { ServerCertificateContext = chain },
          _ => new SslServerAuthenticationOptions { ServerCertificate = certificate.Certificate },
      };
  ```
  `HttpsListenerFactory`; without the filter a PC without IPv6 would lose the second attempt of Kestrel with IPv4:
  ```csharp
  catch (Exception exception) when (exception is AddressInUseException or SocketException { SocketErrorCode: SocketError.AccessDenied } || !HasFallback(endpoint))

  private static bool HasFallback(EndPoint endpoint)
      => endpoint is IPEndPoint { Address: var address } && (address.Equals(IPAddress.IPv6Any) || address.Equals(IPAddress.IPv6Loopback));
  ```
  `Program.cs`:
  ```csharp
  HttpsStart https = HttpsStart.Read(builder.Configuration, DataModule.GetDirectory(builder.Configuration["DatabaseDirectory"]));
  HttpsModule.Config(builder.Services, https, new HttpsEnvironment([.. trustedHosts.Names], PrivateNetworks.GetOwnAddresses, HttpsEndpoint.GetPorts(builder.Configuration), installation is { StartScript: > 0 }));
  string? portProblem = https is { Settings.IsEnabled: true, Problem: null } ? HttpsEndpoint.Add(builder, https.Settings.Port) : null;

  HttpsServer httpsServer = app.Services.GetRequiredService<HttpsServer>();
  if(portProblem is not null) httpsServer.ReportPortProblem(portProblem);
  ```
- **Do not:** call `Listen`, `ConfigureKestrel` with fixed endpoints or `UseHttpsRedirection`; catch the exception of `HttpsStart.Read` (an invalid value must prevent the start).
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Expected:** 35 failed: the tests of Access except the two guards, `HttpsManagerApiTests` except its guard, three of `EventReconnectTests`, and of Connection `ClosingHttp...`, `LiveEvents...` and `TurnedOn...`. All others pass.

### [ ] Step 6: Endpoints, closed HTTP and the notice page

- **Files:** in `Host/Services/` `HttpsManagerApi.cs`, `HttpAccessMiddleware.cs`, `HttpsNoticePage.cs` (create); `Host/Program.cs` (modify)
- **Read first:** `DatabaseCareManagerApi.cs` in `Host/Services`, `IHttpsManagerApi`, `HttpsGuide`; `HttpAccessTests.cs`, `HttpsManagerApiTests.cs`
- **Change:**
  - `HttpsManagerApi.RegisterEndpoints` maps `/api/https-manager`: GET and HEAD `/root-certificate`; PUT `/turn-on` (body `HttpsInput`), `/turn-off`, `/allow-http/{isAllowed:bool}`; POST `/create-root-certificate`. The changes go through `IHttpsManager` and always answer with the `HttpsResult` as JSON: 200, 403 for `Forbidden`, 422 for `Rejected`. The root certificate comes from `HttpsServer.RootCertificate` as PEM with a line break at the end, type `application/x-x509-ca-cert`, file name `HttpsGuide.RootCertificateName`; 404 without one. Register it in `Program.cs` beside the others.
  - `HttpAccessMiddleware(RequestDelegate next, HttpsServer server)` rejects with 403 and `Cache-Control: no-store`. GET or HEAD with `text/html` in `Accept` receives the notice page, everything else the text `CelloManager ist nur noch über HTTPS erreichbar.` HEAD has no body. Always allowed are GET and HEAD of `/health` and of the root certificate. In `Program.cs` it stands after `UsePathBase` and before `UseRouting`.
  - `HttpsNoticePage.Create(HttpsServer server, HttpRequest request)`: complete German HTML document with title and heading `CelloManager ist nur noch verschlüsselt erreichbar`, only inline CSS for light and dark. `Neue Adresse:` with a link to `server.GetAddress(request.Host.Host)`. If HTTPS is faulted: `Die verschlüsselte Verbindung ist zurzeit gestört. Die Störung lässt sich nur am Server-PC beheben: in CelloManager unter „Optionen“, „HTTPS“.` with the first sentence in bold. Only with a root certificate: `Zeigt der Browser dort eine Warnung, richten Sie diesen PC einmalig ein:`, the link `Stammzertifikat herunterladen` with the path base of the request and `download`, `Anleitung für Windows` with `HttpsGuide.Steps` as a numbered list, `HttpsGuide.OtherSystems`, and both fingerprints, labeled `Fingerabdruck (SHA-1, wie ihn Windows zeigt):` and `Fingerabdruck (SHA-256):`. Encode every inserted text with `HtmlEncoder.Default`.
- **Critical code**, `HttpAccessMiddleware`:
  ```csharp
  public async Task InvokeAsync(HttpContext context)
  {
      // The connection decides, because every client can send a header that claims encryption.
      if(context.Features.Get<ITlsHandshakeFeature>() is not null || IsAlwaysAllowed(context.Request) || await IsServerPc(context).ConfigureAwait(false))
      {
          await next(context).ConfigureAwait(false);
          return;
      }

      if(server.Access.Current is not { } open)
      {
          await Reject(context).ConfigureAwait(false);
          return;
      }

      // Also ends event streams and circuits that were opened before.
      using CancellationTokenRegistration closed = open.Register(context.Abort);
      await next(context).ConfigureAwait(false);
  }
  ```
  `IsServerPc` asks the scoped `IFeedbackAccessSource` of the request for `FeedbackAccess.ServerPc`.
- **Do not:** use `Request.IsHttps`: a forwarded header can set it. Do not read `server.Access.Current` twice; a closing between both would be missed.
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Expected:** 7 failed, which step 7 repairs: three of `EventReconnectTests`, Api `ClientPassesTheOutcomeOn`, Connection `ClosingHttp...` and both cases of `LiveEvents...`

### [ ] Step 7: Live state and client

- **Files:** `Host/Services/EventsApiHelper.cs`; in `Client/Core/` `IEventApiConnection.cs`, `EventApi.cs`, `HttpsManagerApi.cs`, `ClientCoreConfig.cs` (modify)
- **Change:** the stream `SsEventNames.HttpsStatus` from `HttpsServer.Status` on the server; in the client everything as for `DatabaseCare`, including a `ReplaySubject` of size 1. `HttpsManagerApi`: a successful request is `HttpsResult.Done`; for an `ApiException` with 403 or 422 it returns the result in the body, and `HttpsResult.Rejected(error.Message)` if that is unreadable or claims success; other exceptions pass on. `ClientCoreConfig`: `IHttpsManagerApi` with `api/https-manager` and `IHttpsManager` as scoped.
- **Follow the pattern in:** `DatabaseCare` in the same files; `Client/Core/FeedbackManagerApi.cs` for the results
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Expected:** 456 passed

### [ ] Step 8: Tab and notice

- **Files:** in `UI/ViewModels/Https/` `HttpsTexts.cs`, `HttpsNoticeViewModel.cs`, `HttpsQuestion.cs`, `HttpsViewModel.cs`; in `UI/Components/Https/` `HttpsNotice.razor`, `HttpsPanel.razor`, `HttpsForm.razor`, `HttpsSetup.razor` (create); `UI/CelloManagerUI.cs`, `UI/_Imports.razor`, `UI/Layout/MainLayout.razor`, `UI/Pages/Options.razor`, `UI/ViewModels/OptionsViewModel.cs` (modify)
- **Read first:** `.claude/skills/flare-blazor/SKILL.md`; `UpdateNotice.razor`, `FeedbackRetentionPanel.razor` and their view models; `HttpsPanelTests.cs`
- **Follow the pattern in:** `UI/ViewModels/Feedback/FeedbackRetentionViewModel.cs` (access, rejection, input against changes from other browsers), `UI/Components/Updates/UpdateNotice.razor`
- **Change:**
  - `OptionsViewModel.HttpsTab = "https"` before `UpdateTab`, in `Options.razor` a tab `HTTPS` in the same frame as "Aktualisierung". `_Imports.razor`: both new namespaces and `ColloManager.Services.Logic.Https`. Register both view models as scoped.
  - `HttpsNotice` below `UpdateNotice` in `MainLayout`, for everybody: a warning with `HttpsTexts.DescribeExpiry` and a button `Zu HTTPS` to `options/https`. Dates always as `dd.MM.yyyy` of the UTC time.
    - Certificate: `Das Zertifikat für HTTPS läuft am {date} ab. Bitte am Server-PC erneuern.` or `... ist am {date} abgelaufen. ...`
    - Root: `Das Stammzertifikat von CelloManager läuft am {date} ab. Bitte am Server-PC ein neues erstellen.` or `... ist am {date} abgelaufen. ...`
  - `HttpsPanel`, in this order; each part only if it has something to say:
    1. Title `HTTPS`, small text `Mit HTTPS kann im Netzwerk niemand mitlesen, und auch andere PCs können CelloManager als App installieren.`
    2. State `Ausgeschaltet`, `Eingeschaltet` or `Eingeschaltet, aber gestört`; `Adresse:` with a link in a new window; `Zertifikat: von CelloManager erstellt, gültig bis {date}, erneuert sich von selbst`, `Zertifikat: eigene Datei, gültig bis {date}` or `Zertifikat: eigene Datei, abgelaufen am {date}`; `Datei: {path}`, `Schlüsseldatei: {path}`, `Passwort: gesetzt`.
    3. Restart as information: `CelloManager startet gerade neu.` or `Bitte CelloManager auf dem Server-PC neu starten, damit die Änderung wirkt.`
    4. Problem as an error if HTTPS is faulted, otherwise as a warning.
    5. Uncovered names as a warning: `Das Stammzertifikat gilt nicht für: {names}. Unter diesen Namen warnt der Browser. Abhilfe schafft ein neues Stammzertifikat.` or for an own file `Das Zertifikat gilt nicht für den Rechnernamen {name}. Unter diesem Namen warnt der Browser.`
    6. `HttpsSetup`, only with a root: heading `Diesen PC einrichten`; `FlareButton` `Stammzertifikat herunterladen` with `Href` and the additional attribute `download`; `FlareCollapse` with `Header="Anleitung für Windows"`, the steps as `ol` and `HttpsGuide.OtherSystems`; both fingerprints with the labels of the notice page.
    7. Why nothing can be changed: fixed: `Die Einstellungen stehen in der Konfiguration des Servers (appsettings.json, Umgebungsvariable oder Argument) und lassen sich nur dort ändern.`; container: `Im Container lässt sich HTTPS nur über die Konfiguration einstellen.`; another computer or proxy: `Ändern lässt sich HTTPS nur an dem PC, auf dem der Server läuft.`; access unknown: nothing. In all these cases no input and no button for a change, except 10.
    8. Rejection without a field as an error.
    9. While turned on: `FlareSwitch` `Andere Rechner dürfen auch HTTP verwenden`, disabled if HTTPS is not running and HTTP is allowed; buttons `Zertifikat ändern` and `HTTPS ausschalten`, hidden while editing. All hidden during the restart.
    10. `Neues Stammzertifikat erstellen` on the server PC if HTTPS is started and turned on without an own file, also with fixed settings and when faulted.
  - `HttpsForm`, if HTTPS is turned off or after `Zertifikat ändern`: radio group `Zertifikat` with `Von CelloManager erstellen` and `Eigene Datei`. Only for the latter `Zertifikatsdatei auf dem Server-PC` (required, hint `PFX-, P12- oder PEM-Datei mit vollständigem Pfad`), `Schlüsseldatei` (hint `Nur für eine PEM-Datei ohne privaten Schlüssel`), `Passwort` (type `password`, `autocomplete="new-password"`). `Port` (1 to 65535; empty: `Bitte einen Port eingeben.`). Buttons `HTTPS einschalten` or `Speichern`, and `Abbrechen` while editing. Every field shows the rejection that belongs to it; any change of the input removes the rejection.
  - Password: if one is stored and the path of the certificate is unchanged, the hint is `Gesetzt. Leer lassen, um es beizubehalten.` and an empty field sends `KeepPassword`. The password is cleared after success.
  - `sealed record HttpsQuestion(string Title, string Text, string Confirmation, Func<Task<HttpsResult>> Change)` and one dialog with `Abbrechen` and the confirmation for all questions:

| Trigger | Title | Text | Confirmation |
| --- | --- | --- | --- |
| Turn on | `HTTPS einschalten?` | restart, firewall | `Einschalten` |
| Save with another port | `Port von HTTPS ändern?` | restart, firewall | `Ändern` |
| Turn off | `HTTPS ausschalten?` | `Andere Rechner dürfen danach wieder HTTP verwenden, und die Adresse mit „https://“ funktioniert nicht mehr.` restart | `Ausschalten` |
| Close HTTP | `HTTP für andere Rechner abschalten?` | `Geöffnete Seiten an anderen Rechnern verlieren sofort die Verbindung, und nicht gespeicherte Eingaben gehen dort verloren. Die bisherige Adresse zeigt danach nur noch einen Hinweis auf die neue. Dieser PC ist nicht betroffen.` | `Abschalten` |
| New root | `Neues Stammzertifikat erstellen?` | `Danach sind alle PCs neu einzurichten. Bis dahin warnen ihre Browser.` | `Neu erstellen` |

    - "restart" is `CelloManager startet dafür neu und ist kurz für niemanden erreichbar. Nicht gespeicherte Eingaben gehen in allen Browsern verloren.` if `CanRestart`, otherwise `Danach ist CelloManager auf dem Server-PC von Hand neu zu starten.` "firewall" is `Der Port {port} muss in der Firewall des Server-PCs freigegeben sein.`
    - Saving with the same port and opening HTTP need no question. However the question for HTTP is closed, the switch shows the state of the server again.
  - `Forbidden` is shown as `Das ist nur an dem PC möglich, auf dem der Server läuft.`; an exception goes to `ErrorDispatcher`. Opening the tab asks for the access again and resets input, question and rejection. A state from the server updates the input only at first, or if the settings changed while nobody is editing.
- **Do not:** compute anything of this in the Razor files; show the password or its length.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests`, then `dotnet build CelloManager.slnx`
- **Expected:** 553 passed; the build succeeds without `RZ10012`

### [ ] Step 9: Documentation and final check

- **Files:** `CHANGELOG.md`, `README.md`, `AGENTS.md`, `docs/service-specification.md`, `Src/CelloManager.UI.Hosting/README.md` (modify)
- **Change:**
  - `CHANGELOG.md`, `Unveröffentlicht`, `Neu`, as last entry: `In den Optionen schaltet der neue Tab „HTTPS“ am Server-PC den verschlüsselten Zugriff ein, mit einem Zertifikat von CelloManager oder einer eigenen Datei. Andere PCs können CelloManager dann auch als App installieren. HTTP bleibt erreichbar und lässt sich für andere Rechner abschalten. Ohne diese Einstellung ändert sich nichts.`
  - `README.md` (German, plain text, no tables or HTML, polite form as around it): a new section `## Verschlüsselter Zugriff (HTTPS)` directly before `## Linux`, with a level-three heading for each of:
    1. turning on in the tab, restart, new address, firewall: the steps of section 6 and its PowerShell command with port 5001;
    2. setting up a Windows PC: the steps of `HttpsGuide` with the comparison of the fingerprint; no administrator rights;
    3. Linux: Firefox under `Einstellungen`, `Datenschutz & Sicherheit`, `Zertifikate anzeigen`, `Zertifizierungsstellen`, `Importieren`; Chrome and Chromium with `certutil -d sql:$HOME/.pki/nssdb -A -t "C,," -n CelloManager -i CelloManager-Stammzertifikat.crt` (package `libnss3-tools`); Android: in the settings search for `CA-Zertifikat` and install the file, names differ by device, Firefox for Android does not use it by default;
    4. without setting up: warning can be clicked away, everything works, but no app and no check of the server;
    5. closing HTTP for other computers and what they see then;
    6. own file: PFX or PEM, path on the server PC, renewal by replacing the file, notice 30 days before the end;
    7. configuration: the six settings, as `appsettings.json` beside the start script and as environment variables `Https__Enabled` and so on; only they count then;
    8. help: new root if the computer was renamed; without a browser delete the folder `Https` in the data folder; the data folder contains private keys, so keep copies of it in a safe place; an older version is reachable over HTTP for everybody.
  - `README.md`, section `### Docker (Hinweise für die IT-Betreuung)`: HTTPS only through `-e Https__Enabled=true -p 5001:5001`; the name for the browsers in `TrustedHosts__0`; the addresses of the container are not those of the host, so use a name.
  - `README.md`, other places: section 5 mentions the new section for an encrypted connection; in the help `Am Server-PC funktioniert es, an anderen Rechnern nicht` the address begins with `http://`, or with `https://` and port 5001 if HTTPS is turned on.
  - `AGENTS.md`: `/api/https-manager` in the list of endpoints; `Https` in the list of UI areas; in "Website architecture" that `HttpAccessMiddleware` stands after the path base and before all endpoints, recognizes encryption by the connection and ends open connections when HTTP is closed. "Deployment constraints": the default stays plain HTTP without a certificate and every feature must work there; HTTPS is an option of the operator (`docs/features/https.md`), never a requirement or the solution to a problem; the ban on redirection, HSTS and `Secure` cookies stays; tests and agents never add certificates to a store. Adapt the sentence about installation and service workers.
  - `docs/service-specification.md`: `15000 HTTPS` in the list of `EventId` ranges.
  - Host `README.md`: new section `## HTTPS` with the settings, the folder `Https` and its permissions, the named keys `CelloManager.Https.*` of Windows, the order of address sources and the behavior of proxies when HTTP is closed; intermediate certificates of an own file are added to the intermediate store of the user on Windows. "Install and offline behavior": available to other computers with HTTPS and a trusted certificate; remove "This is not planned".
- **Do not:** change the specifications; the reviewer sets their status.
- **Run:** `dotnet build CelloManager.slnx`; the four test commands; `git status --short`
- **Expected:** no `RZ10012`, no `NotImplementedException` in `Src/**/Https/`; 272, 730 (8 skipped), 553 and 456 passed; only files of the scope are listed. One new warning S6667 in `HttpsServer` is intended.

## UI checks for phase 7

With a disposable host and `--DatabaseDirectory` only; in this order, at 1280 and 390 pixels width. Never install the certificate in a store on the development PC.

1. `options/https` without HTTPS: "Ausgeschaltet" and the form; both choices and all fields can be reached with Tab and the arrow keys.
2. Start with `--Https:Enabled=true --Https:Port=5301`, open the HTTPS address and click the warning away: page, tab and live state appear, after reloading as well; the console shows only the refused service worker. The tab is locked and says why.
3. Download and guide work in the tab; the fingerprint breaks within the frame at 390 pixels.
4. With `--Https:AllowHttp=false` from another address, for example WSL: the notice page appears in light and dark and the link to the certificate works. `http://127.0.0.1` still shows CelloManager.
5. Turn on and off in the tab with a host started without the script: the question names the manual restart, and after the restart HTTPS is running.
6. **Not possible for an agent:** set up a real second PC by the guide and install the app; Edge, Firefox and Android; the restart by the real start script of a release; the firewall.

## Handover

Leave all changes uncommitted on `task/optional-https`. Report the changed files, the result of every check, deviations and open points, with the UI checks as open. Then stop.

The reviewer follows phases 6 to 8 of `Workflow.md`, including `security-review`, and additionally in the same commit:

- sets the status of `docs/features/https.md` to `implemented`;
- removes `(approved)` from R19 in `docs/features/server-operation.md` and R13 in `docs/features/app-layout.md`, adds "HTTPS" to the list of tabs in R10 there, and adapts the sentences that contradict them: the decision "Gewählt: einfaches HTTP. Verworfen: HTTPS." and the delimitation on installing the app;
- moves this plan to `plans/done/`.

Commit message, to be adjusted if another model implemented the plan:

```text
Add optional HTTPS

The options of the server PC or the configuration turn on HTTPS beside
HTTP. CelloManager creates a root certificate that can only confirm its
own names and private addresses, or uses a file of the operator. The
certificate is renewed or replaced without a restart.

HTTP can be closed for other computers, which then only see a page with
the new address. A problem with HTTPS never prevents the start and never
opens HTTP again. Without the setting nothing changes.

Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>
```

## Completion checklist

- [ ] Contracts: `HttpsContractTests` (step 1)
- [ ] R6, R7: `CertificateAuthorityTests` (step 2)
- [ ] R8 to R10, R12 to R16, R19 to R26 and the failure cases on the server: Core tests (steps 2 to 4)
- [ ] R1 to R5, R22, R28: `HttpsConnectionTests` (steps 5 to 7)
- [ ] R11, R17 to R19, R26: `HttpAccessTests`, `HttpsManagerApiTests` (steps 6 and 7)
- [ ] Live state: `EventReconnectTests` (step 7)
- [ ] User interface of R9 to R11, R13, R15, R16, R20, R21, R23, R26 and app-layout R13: UI tests (step 8)
- [ ] R27 and the other documents (step 9), status left to the reviewer
- [ ] No stub left, no `RZ10012` (step 9)
- [ ] UI checks reported as open
