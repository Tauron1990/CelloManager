# Automatic update

- **Status:** ready
- **Recommended implementer:** Opus, because steps 3, 4 and 7 to 9 decide about the production databases during process changes and failures, and tests cover power failures, closed windows and virus scanners only partly.
- **Goal:** CelloManager reports a new release in every browser and installs it after one click. Data is saved before, and a version that does not start is replaced by the previous one with the old data.
- **Specification:** [docs/features/auto-update.md](../../docs/features/auto-update.md), R1 to R23 with failure cases, data and delimitation

## Design in short

- The start script starts the version named in the first line of `Versionen\aktiv.txt`. It starts again on exit code **10**, ends silently on 0 and shows an error on everything else. All other logic is C#.
- The running server downloads, verifies and unpacks the release to `Versionen\<number>`, stores it as `Pending` in `aktiv.txt` and shuts down normally with code 10. **Storing `Pending` is the switch of R13.** The first line keeps naming the old version until the new one is confirmed.
- The script therefore starts the *old* version again. It sees `Pending` and becomes the **supervisor** before any service or database exists: it saves the databases, starts the new version as a child process and waits at most two minutes.
- The **new version confirms itself** after its web server listens, by making itself `Active` in `aktiv.txt`. This is the commit point of R17. Until then it answers every request with 503, so no booking can get lost by the way back.
- If the new version ends or does not confirm in time, the supervisor first stores the failure, then restores the databases, clears `Pending` and returns 10. The script starts the old version. If the way back fails, the code is 1, so there is no loop.
- After the confirmation the supervisor stays as the parent process and passes on the exit code of the server. Until the next start of the script there are two processes in the Task Manager.
- **Contract between versions:** the format of `aktiv.txt`, exit code 10, `CELLOMANAGER_STARTSKRIPT` and `CELLOMANAGER_ERSTSTART` are read by older and newer versions. They must stay compatible.

## Acceptance criteria

| Requirement | Criterion | Check |
| --- | --- | --- |
| R1 | The server checks 15 seconds after the start and then every 24 hours; a failed check does not end this; the start is not delayed | `UpdateManagerTests.ServiceChecksShortlyAfterTheStartAndThenDaily` |
| R2 | "Jetzt prüfen" causes at most one request per minute, failed ones included; otherwise the last result stays | `AtMostOneRequestPerMinuteIsSent`, `UpdatePanelTests.CheckIsSentToTheServer`, `UpdateApiTests.ResultOfACheckArrivesInEveryBrowser` |
| R3 | Only the latest published release is offered: higher number (numeric comparison), matching ZIP with checksum, no draft, no prerelease | `OnlyAHigherNumberIsOffered`, `GitHubReleaseSourceTests.UnusableReleaseIsNotOffered` |
| R4 | The tab "Aktualisierung" (`options/update`) is directly before "Meldungen"; the notice is on every page and leads there | `OptionsTabsTests`, `UpdateNoticeTests.NewVersionIsAnnouncedWithALinkToTheOptions` |
| R5 | The changes are shown as text; HTML in them is never executed | `HtmlInTheChangesIsShownAsText` |
| R6 | Every user can start the update after a confirmation. The browser sends neither address nor version | `InstallationNeedsAConfirmation`, `ForeignAddressesInTheAnswerAreIgnored`, `ReadingRequestsAndForeignWebsitesTriggerNothing` |
| R7 | At most one update runs; further requests join it and see the progress | `SecondInstallationJoinsTheRunningOne`, `ProgressIsShownOnEveryPage`, `RunningInstallationReplacesTheButton` |
| R8 | Download only by HTTPS from `Tauron1990/CelloManager`; wrong SHA-256: deleted, nothing changed | `LatestReleaseIsReadFromTheRepository`, `WrongChecksumDiscardsTheDownload` |
| R9 | No file outside the target folder; free space is checked before the download | `EntryOutsideOfTheTargetFolderIsRejected`, `MissingSpaceIsNoticedBeforeTheDownload`, `SizeOfTheDatabasesIsTakenIntoAccount` |
| R10 | The running version stays unchanged until the restart; accepted bookings are stored before the end | `OtherFilesOfTheInstallationStayUnchanged`; normal shutdown through `StopApplication`, whose storing is covered by the existing `DataOperationManagerShutdownTests` |
| R11 | `spools.db` and `tasks.db` of the used folder are saved between the end of the old and the first access of the new version. If this fails, the old version starts. The last three automatic backups stay | `DatabaseBackupTests`, `WithoutABackupTheNewVersionIsNotStarted`, `StartScriptTests.ReadyVersionReplacesThePreviousOne` |
| R12 | All start arguments apply after the restart | `StartScriptTests.ReadyVersionReplacesThePreviousOne` (folder with spaces, port) |
| R13 | One folder `Versionen\<number>` per version; the file is switched only when the new version is complete | `InstallationTests`, `CompletePackageIsUnpackedAndMarkedAsPending`, `IncompletePackageIsRejected` |
| R14 | The ZIP has the same structure, with `CelloManager starten.cmd` and `LIESMICH.txt` on top | `scripts\New-Release.ps1`, which starts the extracted ZIP through the script |
| R15 | After a successful start only the running and the previous version stay; problems are only logged | `CleanUp...` and `ProblemsOfTheCleanUpAreOnlyLogged` in `UpdateInstallerTests`, `StartScriptTests` |
| R16 | Not ready within two minutes or ended before: the previous version starts with the backup; the failed one is not started again by itself | `UpdateSupervisorTests`, `StartScriptTests.BrokenVersionIsReplacedByThePreviousOne` |
| R17 | Once the version was ready, nothing is ever restored automatically | `CrashAfterTheVersionWasReadyRestoresNothing`, `VersionThatBecomesReadyWhileItIsEndedIsStartedAgain` |
| R18 | `appsettings.json` beside the script applies to all versions and overrides the bundled one; it and `Log` survive updates | `StartScriptTests.ScriptStartsTheActiveVersionWithTheSettingsBesideIt`, `OtherFilesOfTheInstallationStayUnchanged` |
| R19 | A browser with another version than the server reloads once; if that does not help, it asks instead of looping | `UpdateNoticeTests`, `BrowserAsksForChangedFiles`; real browser: manual |
| R20 | Without the start script the tab shows the version, the reason and a link to the download | `ObstacleIsNamedAndPreventsTheInstallation`, `ObstacleIsExplainedWithALinkToTheDownload` |
| R21 | The update never changes the start script; if a newer one is needed, the installation by hand is offered | `PackageWithANewerStartScriptIsRejected`, `StartScriptComesFromTheMarkerInTheNotes`, the two tests of R20 |
| R22 | Autostart shortcut, firewall rule and address work after an update; no administrator rights | Port in `StartScriptTests`; the rest manual |
| R23 | `LIESMICH.txt` describes the update, the one-time switch from 2.1.0 and the installation by hand | Review in step 11 |

Failure cases:

| Case | Expected | Check |
| --- | --- | --- |
| GitHub unreachable or limiting | Normal work; the tab shows the failed check and the last result | `FailedCheckKeepsTheLastResult`, `FailedCheckIsShownTogetherWithTheLastResult` |
| Interrupted download or wrong checksum | Message, leftovers deleted, new attempt possible | `InterruptedDownloadLeavesNothingBehind`, `FailedInstallationIsReportedAndCanBeRepeated` |
| No space or write-protected folder | Cancelled before the restart with a clear message | `MissingSpaceIsNoticedBeforeTheDownload`, `WriteProtectionIsReported` |
| Power failure before the switch | The old version starts; leftovers are removed | `CleanUpRemovesLeftoversOfAnInterruptedUpdate` |
| Power failure after the switch, before the first ready start | Next start is still the first start; the backup is not overwritten | `InterruptedFirstStartKeepsItsBackup`, `ExistingBackupOfTheSameUpdateIsKept`, `InterruptedWayBackIsContinuedWithoutAnotherStart` |
| Virus scanner removes files | The start fails and R16 applies | `BrokenVersionIsReplacedByThePreviousOne`, `ProgramThatCannotBeStartedIsReplaced` |
| Two users click at once | One update, both see the progress | `SecondInstallationJoinsTheRunningOne` |
| Browser closed during the update | Loads the new interface when opened again | `BrowserAsksForChangedFiles`, `OtherServerVersionReloadsThePageOnce` |
| The failed version is still the latest | The tab names the failure; a new attempt only by a click, never automatically | `FailedUpdateStaysVisibleAndCanBeRepeatedByHand` |
| The previous version does not start either | The window shows the error and the place of the backup; no loop | `IfNoVersionStartsTheWindowShowsTheErrorAndEnds`, `FailedWayBackStopsAndCanBeContinuedLater` |

Data: the installation folder holds the versions, the active one and the last result; the database folder holds the backups in `Sicherungen`. The database schema does not change. GitHub receives only the query with a general program name (`OnlyTheGeneralProgramNameIsSent`).

## Scope

- **Implement the stubs** in `NewUI/CelloManager.Core/Logic/Updates/`: `Installation`, `InstallationStateFile`, `UpdateStartup`, `DatabaseBackup`, `UpdateSupervisor`, `GitHubReleaseSource`, `UpdateInstaller`, `UpdateManager`, `UpdateCheckService`; in `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/`: `UpdateManagerApi`, `EventApi.UpdateStatus`. Signatures and XML documentation are final.
- **Create in Core `Logic/Updates/`:** `FileRetry.cs`, `VersionLauncher.cs`, `ServerRestart.cs`, `InstallationStartUp.cs`, `UnavailableInstaller.cs`, `UpdateModule.cs`; test `NewUI/CelloManager.Core.Tests/Updates/InstallationStartUpTests.cs`.
- **Create in the host project** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/`: `UpdateStart.cs`, `Services/UpdateManagerApi.cs`.
- **Create in** `NewUI/CelloManager.UI/`: `PageReloader.cs`, `wwwroot/pageReload.js`, `ViewModels/UpdateStepText.cs`, `ViewModels/UpdateViewModel.cs`, `ViewModels/UpdateNoticeViewModel.cs`, `Components/UpdatePanel.razor`, `Components/UpdateNotice.razor`.
- **Modify:** `ColloManager.Services/SerializerContext.cs`; Core `Data/DataModule.cs`; host `Program.cs`, `Logging.cs`, `Services/EventsApiHelper.cs`, `CelloManager.UI.Hosting.csproj`; client `Core/ClientCoreConfig.cs`; UI `CelloManagerUI.cs`, `ViewModels/OptionsViewModel.cs`, `Pages/Options.razor`, `Layout/MainLayout.razor`; `scripts/deployment/CelloManager starten.cmd`, `scripts/New-Release.ps1`; `README.md`, `NewUI/CelloManager.UI.Hosting/README.md`, `CHANGELOG.md`, `AGENTS.md`, `Workflow.md`, `docs/service-specification.md`.
- **Unchanged:** database schema and migrations, `RepositoryStartUp`, `CrossSiteProtectionMiddleware`, `Directory.Build.props`, `.github/workflows/release.yml`, the service worker, the specification. No new packages.
- **Out of scope:** update without a click or on a schedule, choosing or going back to older versions, partial downloads, prereleases, proxy settings, ZIP upload, signatures. Version 2.1.0 cannot update itself. An update does not replace `LIESMICH.txt` or the start script beside `Versionen`.

## Assumptions and blockers

- **Confirmed:** GitHub returns `digest`, `state` and `size` for the asset of the published release 2.1.0; `ProcessStartInfo.KillOnParentExit` exists in .NET 11.0.1; a trial implementation of all steps passes all tests, and `New-Release.ps1` runs with it without `-Upload`.
- **Confirmed by the user:** after a failed update a new attempt starts only by a click of a user, never automatically. The button therefore stays available.
- **Not verifiable here:** whether Windows shows its firewall dialog again for the new program path. The port rule from the guide is independent of the path. See the manual checks.
- A ZIP extracted by hand over an existing installation overwrites `aktiv.txt`; there is no automatic backup then. The guide says to save the data first.
- **Blockers:** none.

## Rules for this task

- Never open, replace or migrate a real user database (`%APPDATA%\Tauron\CelloManager`, `%LOCALAPPDATA%\Tauron\CelloManager\App.db`). Never start the host or `CelloManager starten.cmd` without an explicit `--DatabaseDirectory` with a disposable folder. Host tests use `IsolatedHostFactory`.
- `StartScriptTests` run the real script and host in a temporary installation. They are skipped while another CelloManager runs on the machine; a skipped test does not count as passed. Do not end a CelloManager that you did not start; report it.
- Do not change anything on GitHub and never use `New-Release.ps1 -Upload`. Tests must not send requests to GitHub.
- Everything must work over plain HTTP from another machine: no HTTPS redirect, no dependency on secure contexts. `GET` endpoints never change state.
- The start script stays a small plain ASCII batch file with CRLF line ends, without PowerShell: Bitdefender quarantined an earlier version.
- MVVM with ReactiveUI: logic in view models, commands through `CommandHelper`, subscriptions into `CompositeDisposable`. Use Flare components and read `.claude/skills/flare-blazor/SKILL.md` before UI work.
- Constructor injection, functions under 40 lines, file-scoped namespaces, nullable enabled. Every test file starts with `// ReSharper disable All`.
- Code, comments and commit messages in English; texts for users, `README.md` and `CHANGELOG.md` in German with real umlauts; the batch file uses "ue" and so on.
- In-app links are base-relative (`options/update`, not `/options/update`).
- Do not commit, merge, push or move the plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/auto-update`; **base branch:** `RemanigItems`
- **Commit:** `856263517e3ce41e72f102403e52389140aa2d2f`
- **Protected files**, all below `NewUI/`:
  - `CelloManager.Core.Tests/Updates/`: `DatabaseBackupTests.cs`, `FakeReleaseSource.cs`, `GitHubReleaseSourceTests.cs`, `InstallationTests.cs`, `UpdateInstallerTests.cs`, `UpdateManagerTests.cs`, `UpdateStartupTests.cs`, `UpdateSupervisorTests.cs`, `UpdateTestDirectory.cs`
  - `ColloManager.Services.Tests/UpdateStatusSerializationTests.cs`
  - `CelloManager.UI.Tests/`: `FakePageReloader.cs`, `FakeUpdateManager.cs`, `UpdateNoticeTests.cs`, `UpdatePanelTests.cs` and the adapted `EditorTestContext.cs`, `MainLayoutTests.cs`, `OptionsTabsTests.cs`, `OrderTestContext.cs`
  - `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/`: `FakeReleaseSource.cs`, `StartScriptTests.cs`, `UpdateApiTests.cs` and the adapted `EventReconnectTests.cs`, `IsolatedHostFactory.cs`
- **Before the implementation:**

  | Project | Total | Failed | Expected failure |
  | --- | --- | --- | --- |
  | Services | 37 | 2 | `NotSupportedException`: no JSON metadata for `UpdateStatus` |
  | Core | 273 | 119 | `NotImplementedException` of the stubs, directly or as the wrong exception type; once a timeout because the stub creates no timer |
  | UI | 221 | 31 | The tab, the notice and their texts are missing |
  | Hosting | 192 | 15 | Unregistered `IUpdateManager`, missing endpoints, headers and script behavior; two `EventReconnectTests`, because the new stream is not read yet |

- **Regression guards** that already pass: `DownloadWithAnotherSizeFails` (2), `NothingIsShownWithoutANewVersion`, `MissingProgramIsReported` (2), `BrowserAsksForChangedFiles` for `blazor.webassembly.js`.
- **Baseline before the tests were added:** Services 35, Core 152, UI 190, Hosting 176, all passed.
- **Commands**, from the repository root:

  ```powershell
  dotnet test --project .\NewUI\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj
  dotnet test --project .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
  dotnet test --project .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
  dotnet test --project .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
  ```

  The steps call them "Services tests", "Core tests", "UI tests" and "Hosting tests".

## Preflight

- `git branch --show-current` prints `task/auto-update`; `git status --short` prints nothing.
- `git diff 856263517e3ce41e72f102403e52389140aa2d2f -- NewUI` prints nothing.
- `Get-Process CelloManager.UI.Hosting -ErrorAction SilentlyContinue` prints nothing; otherwise stop and report.
- The four commands give the counts of the table above. All failing tests are failures, not build errors.

## Steps

All projects compile after every step. The numbers of failing tests were measured by replaying these steps.

### [x] Step 1: Transport the status

- **Files:** `NewUI/ColloManager.Services/SerializerContext.cs` (modify)
- **Change:** add `[JsonSerializable(typeof(UpdateStatus))]` after the entry for `OrderMail`, with `using ColloManager.Services.Logic.Updates;`.
- **Run:** Services tests. **Expected:** 37 passed.

### [x] Step 2: Store and evaluate the state of the installation

- **Files:** `Installation.cs`, `InstallationStateFile.cs`, `UpdateStartup.cs` (modify), `FileRetry.cs` (create), all in `NewUI/CelloManager.Core/Logic/Updates/`
- **Read first:** `InstallationTests.cs`, `UpdateStartupTests.cs`, `InstallationState.cs`, `PendingUpdate.cs`
- **Change:**
  - `FileRetry` (internal static): `Run(Action)` and `TResult Run<TResult>(Func<TResult>)`. Repeats on `IOException` or `UnauthorizedAccessException`, 20 attempts with 250 ms between them; the last exception escapes. Reason: virus scanners open new files for a short time.
  - `Installation` becomes `partial` and gets `VersionsDirectory`, `SettingsFile` (`appsettings.json` in the root), `LogDirectory` (`Log` in the root), `GetVersionDirectory(string version)` and `static bool IsVersion(string? text)` with the generated regex `\A\d{1,9}\.\d{1,9}\.\d{1,9}\z`. `Detect` returns an installation only if the folder name is a version and its parent is named `Versionen` (ignoring case); `StartScript` is 0 if the variable is not a plain number.
  - `InstallationStateFile.Read`: null without a file or without a version in the first line. The first line always wins over the `Active` of the JSON; unreadable JSON gives a state with only the active version. Read through `FileRetry`.
  - `InstallationStateFile.Write`: see the code. `InstallationState` is serialized with the default options.
  - `UpdateStartup.Decide`: see the code. `Confirm` reads the state, throws `InvalidOperationException` unless this version is pending without a failure, and writes `Active` = this version, `Previous` = the former active one, no `Pending`, `LastUpdate` = success with the given time.
- **Critical code:** body of `Write`:
  ```csharp
  string temporary = _path + ".tmp";
  using (FileStream stream = File.Create(temporary))
  {
      // The start script needs CR LF. The JSON has no line breaks.
      stream.Write(Encoding.UTF8.GetBytes($"{state.Active}\r\n{JsonSerializer.Serialize(state)}\r\n"));
      stream.Flush(true);
  }

  FileRetry.Run(() => File.Move(temporary, _path, true));
  ```
  Body of `Decide`:
  ```csharp
  if(installation is null || state?.Pending is not { } pending) return StartMode.Normal;

  if(installation.StartScript > 0 && string.Equals(installation.Version, state.Active, StringComparison.Ordinal)) return StartMode.Supervise;

  return pending.Failure is null
      && string.Equals(installation.Version, pending.Version, StringComparison.Ordinal)
      && string.Equals(firstStart, pending.Version, StringComparison.Ordinal)
      ? StartMode.FirstStart
      : StartMode.Refuse;
  ```
- **Do not:** write the new version into the first line when an update becomes pending. The script would start it without backup and supervisor.
- **Run:** Core tests. **Expected:** 88 failed, none of them in `InstallationTests` or `UpdateStartupTests`.

### [x] Step 3: Save and restore the databases

- **Files:** `DatabaseBackup.cs` (modify)
- **Read first:** `DatabaseBackupTests.cs`
- **Change:**
  - Backup folder: `<database folder>\Sicherungen\<Since in UTC as yyyy-MM-dd_HH-mm-ss>_vor_<version>`, culture invariant. The name depends only on the `PendingUpdate`, so a repeated first start finds the existing backup.
  - `Create`: return if the folder exists. Otherwise copy `spools.db` and `tasks.db`, as far as they exist, into the same name with `.tmp` (an old one is deleted first), then rename it. Only the final name marks a complete backup. Afterwards remove old backups: only folders that match the name pattern, never the current one, sorted by name, so that three remain; ignore `IOException` and `UnauthorizedAccessException` there.
  - `Restore`: nothing without a complete backup; otherwise the code below per database. It must be repeatable.
- **Critical code:** copying during `Create`:
  ```csharp
  // SQLite includes the write-ahead log that a killed server leaves behind; a plain file copy would lose it.
  private static void Copy(string source, string target)
  {
      using SqliteConnection input = Open(source, SqliteOpenMode.ReadWrite);
      using SqliteConnection output = Open(target, SqliteOpenMode.ReadWriteCreate);
      input.BackupDatabase(output);
  }

  private static SqliteConnection Open(string path, SqliteOpenMode mode)
  {
      SqliteConnection connection = new(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ConnectionString);
      connection.Open();
      return connection;
  }
  ```
  Loop body of `Restore` (`IncompleteSuffix` is `.tmp`; `CopyToDisk` copies the streams and ends with `Flush(true)`):
  ```csharp
  string source = Path.Combine(directory, name);
  string target = Path.Combine(databaseDirectory, name);
  string temporary = target + IncompleteSuffix;
  if(File.Exists(source)) CopyToDisk(source, temporary);

  // A write-ahead log of the new version would damage the restored database, so it has to go first.
  FileRetry.Run(() => File.Delete(target + "-wal"));
  FileRetry.Run(() => File.Delete(target + "-shm"));
  FileRetry.Run(() => File.Delete(target + "-journal"));
  if(File.Exists(source)) FileRetry.Run(() => File.Move(temporary, target, true));
  else FileRetry.Run(() => File.Delete(target));
  ```
- **Do not:** use `File.Copy` for the backup: SQLite runs in WAL mode, and a killed server leaves committed bookings in the `-wal` file. Do not keep pooling on: open handles would block the restore.
- **Run:** Core tests. **Expected:** 79 failed, none in `DatabaseBackupTests`.

### [x] Step 4: Supervise the first start

- **Files:** `UpdateSupervisor.cs` (modify), `VersionLauncher.cs` (create)
- **Read first:** `UpdateSupervisorTests.cs`, `IVersionLauncher.cs`, `IVersionProcess.cs`
- **Change:**
  - `Run`: without a pending update return `RestartExitCode`. Failure = the stored `Pending.Failure`, or the failed backup (`Die Datenbanken konnten nicht gesichert werden: <message>`), or the result of watching. Without a failure return the exit code of the version, otherwise the way back.
  - Watching: a failed `launcher.Start` is a failure (`Die neue Version konnte nicht gestartet werden: <message>`). Then the code below. `WaitForResult` polls every 250 ms and returns true as soon as the process has ended, `stopping` is cancelled or the update is confirmed, and false once `startLimit` is over. Confirmed means that `file.Read()?.Active` is the new version. `ClosingTime` is one second.
  - Way back: the code below in a `try`; any exception reports `FEHLER: Das Update auf Version <v> ist fehlgeschlagen, und der alte Stand konnte nicht wiederhergestellt werden: <message>` and returns 1. If the backup folder exists, both reports end with ` Sicherung: <folder>`.
  - `VersionLauncher(Installation installation)`: starts `Versionen\<version>\CelloManager.UI.Hosting.exe` as below, without changing the working directory. `Exit` completes with the exit code after `WaitForExitAsync`; `Kill` ends the process tree.
- **Critical code:** watching the started process:
  ```csharp
  using (process)
  {
      if(!await WaitForResult(process, update, stopping).ConfigureAwait(false))
      {
          process.Kill();
          await process.Exit.ConfigureAwait(false);

          // The version may have become ready while it was being ended; then it already accepted data.
          return IsConfirmed(update)
              ? (UpdateStartup.RestartExitCode, null)
              : (0, "Die neue Version wurde nicht rechtzeitig bereit.");
      }

      int exitCode = await process.Exit.ConfigureAwait(false);
      if(IsConfirmed(update)) return (exitCode, null);

      // Closing the window ends the new version first; its end is no failure then.
      await Task.Delay(ClosingTime, CancellationToken.None).ConfigureAwait(false);
      return stopping.IsCancellationRequested ? (0, null) : (0, $"Die neue Version hat sich beim ersten Start beendet (Code {exitCode}).");
  }
  ```
  Way back:
  ```csharp
  // Stored first, so that a power failure during the way back continues it instead of starting the version again.
  InstallationState state = file.Read() ?? throw new InvalidOperationException("The state of the installation is missing.");
  file.Write(state with { Pending = update with { Failure = failure } });
  backup.Restore(update);
  file.Write(state with { Pending = null, LastUpdate = new UpdateResult(update.Version, DateTimeOffset.UtcNow, failure) });
  report($"Das Update auf Version {update.Version} ist fehlgeschlagen. {failure} Version {state.Active} wird mit den Daten von vor dem Update gestartet.{hint}");
  return UpdateStartup.RestartExitCode;
  ```
  Start:
  ```csharp
  ProcessStartInfo info = new(Path.Combine(installation.GetVersionDirectory(version), Installation.ExecutableName), arguments)
                          {
                              UseShellExecute = false,
                              KillOnParentExit = true,
                          };
  info.Environment[Installation.FirstStartVariable] = version;
  ```
- **Do not:** join the arguments to one text (folders contain spaces); restore before `Failure` is stored (an interruption would start the failed version again); return 10 when the way back failed (endless loop in the script).
- **Run:** Core tests. **Expected:** 66 failed, none in `UpdateSupervisorTests`.

### [x] Step 5: Read releases from GitHub

- **Files:** `GitHubReleaseSource.cs` (modify)
- **Read first:** `GitHubReleaseSourceTests.cs`, `ReleaseInfo.cs`
- **Change:**
  - `GetLatest`: `GET https://api.github.com/repos/Tauron1990/CelloManager/releases/latest`, header `Accept: application/vnd.github+json`, `User-Agent: CelloManager` and nothing else. Limit 8 seconds. 404 means null, other error codes throw.
  - A release counts only if it is neither draft nor prerelease, its tag is `v` plus a number that passes `Installation.IsVersion`, and the asset `CelloManager-<number>-win-x64.zip` has `state` `uploaded`, a size above 0 and a digest `sha256:` with 64 hexadecimal digits. Otherwise null.
  - Page and download address are **built** from repository, tag and asset name (`https://github.com/Tauron1990/CelloManager/releases/tag/<tag>` and `/releases/download/<tag>/<asset>`). Never use addresses from the answer.
  - `StartScript` comes from the marker `<!-- Startskript: N -->` in the notes (regex `<!--\s*Startskript:\s*(\d{1,6})\s*-->`), 0 without it. Notes: marker removed, line ends `\n`, trimmed, at most 20,000 characters.
  - `Download`: `ResponseHeadersRead`, limit of 60 seconds without new data (renewed after each read), reports each percentage once. More or fewer bytes than `release.Size` throw `HttpRequestException`; stop as soon as there are more.
- **Run:** Core tests. **Expected:** 42 failed, none in `GitHubReleaseSourceTests`.

### [x] Step 6: Install a release and clean up

- **Files:** `UpdateInstaller.cs` (modify)
- **Read first:** `UpdateInstallerTests.cs`, `IUpdateInstaller.cs`, `UpdateException.cs`
- **Change:** `Prepare` and `CleanUp` share one `SemaphoreSlim`. Working folder is `Versionen\.update`; it is deleted before and after every attempt. Order in `Prepare`:
  1. Free space, see the code. Message: `Es ist zu wenig Speicherplatz frei. Benötigt werden etwa <n> MB.`
  2. `Downloading`: to `.update\paket.zip`.
  3. `Verifying`: compare the SHA-256 of the file on disk, ignoring case.
  4. `Extracting`: `ZipFile.ExtractToDirectoryAsync` to `.update\inhalt`. It rejects entries outside of the folder with an `IOException`; do not extract entries by hand.
  5. Content: start script, `Versionen\<v>\CelloManager.UI.Hosting.exe` and `Versionen\<v>\wwwroot\index.html` must exist. The number in the script of the ZIP (multiline regex `^set "CELLOMANAGER_STARTSKRIPT=(\d{1,6})"\s*$`) must not be higher than `installation.StartScript`.
  6. Move `inhalt\Versionen\<v>` to `Versionen\<v>` through `FileRetry`; an existing folder of a failed attempt is deleted first. Then write the state with `Active` = the running version and `Pending` with the current time. If writing fails, delete the new folder again and rethrow.

  Every failure becomes an `UpdateException` with a German text that says what to do and that nothing was changed: interrupted or cancelled download, wrong checksum, damaged ZIP (`InvalidDataException`), incomplete package, newer start script, `IOException`/`UnauthorizedAccessException` (write rights, space, virus scanner). `LastUpdate` comes from the state file.

  `CleanUp` deletes `.update` and all version folders except the running one and `Previous` of the state; if that is unknown, it keeps the next lower version. Other folders stay. Failures are only logged (event ids 7010 for one folder, 7011 for the rest).
- **Critical code:** free space (`SpaceFactor` is 4: ZIP, about twice its size unpacked, reserve):
  ```csharp
  long program = release.Size * SpaceFactor;
  long databases = Directory.Exists(databaseDirectory) ? new DirectoryInfo(databaseDirectory).EnumerateFiles("*.db*").Sum(file => file.Length) : 0;
  bool isSameDrive = string.Equals(Path.GetPathRoot(installation.RootDirectory), Path.GetPathRoot(Path.GetFullPath(databaseDirectory)), StringComparison.OrdinalIgnoreCase);
  if(freeSpace(installation.RootDirectory) < (isSameDrive ? program + databases : program) || freeSpace(databaseDirectory) < databases)
  ```
- **Do not:** copy the start script, `LIESMICH.txt` or `aktiv.txt` from the ZIP.
- **Run:** Core tests. **Expected:** 21 failed, all in `UpdateManagerTests`.

### [x] Step 7: Manage checks and updates in the server

- **Files:** `UpdateManager.cs`, `UpdateCheckService.cs` (modify), `ServerRestart.cs`, `InstallationStartUp.cs`, `UnavailableInstaller.cs`, `UpdateModule.cs` (create), all in `Logic/Updates`; `NewUI/CelloManager.Core/Data/DataModule.cs` (modify); `NewUI/CelloManager.Core.Tests/Updates/InstallationStartUpTests.cs` (create)
- **Read first:** `UpdateManagerTests.cs`, `NewUI/CelloManager.Core/RepositoryStartUp.cs`
- **Change:**
  - `UpdateManager`: a `BehaviorSubject<UpdateStatus>`, changed only under one `Lock`; `Status` is `DistinctUntilChanged().ObserveOn(Scheduler.Default)`, so that a slow browser never blocks the update. The first state contains the version with three parts, the obstacle and `installer.LastUpdate`.
  - `Check`: serialized by a `SemaphoreSlim`. Returns without a request if the last one, successful or not, was less than a minute ago. A failure is logged as *Information* (7001, otherwise it would appear as a message in every browser) and sets `CheckError` to `GitHub ist nicht erreichbar oder begrenzt die Anfragen.`; the last result stays. Only a version above `appVersion` becomes `Available`.
  - Obstacle: `NotStartedByScript` without an installation or with `StartScript` 0, `StartScriptOutdated` if the release needs a higher number, otherwise `None`.
  - `Install`: under the lock. Running: return null. No release or an obstacle: return an `ErrorMessage` with the name `Aktualisierung`. Otherwise the code below. The task prepares the release (7002), then sets `Restarting`, waits one second so that browsers receive it, logs 7003 and calls `Restart`. A failure (7004) sets `InstallError`, resets `Step` and allows a new attempt; the message comes only from an `UpdateException`, for others use a general text that points to the log. After a success `_isInstalling` stays true.
  - `UpdateCheckService`: wait `FirstCheck`, then check and wait `Interval` in a loop, both with the `TimeProvider`. Exceptions of a check are ignored; the manager reports them.
  - `ServerRestart(IHostApplicationLifetime)`: `IsRequested`, and `Restart` sets it before `StopApplication()`. The normal shutdown finishes open requests and drains the database queue (R10); never use `Environment.Exit`.
  - `InstallationStartUp(Installation? installation, bool isFirstStart, UpdateInstaller? installer, TimeProvider, ILogger<InstallationStartUp>)` implements `IHostedLifecycleService`. `IsReady` is true from the beginning unless it is a first start. `StartedAsync` as below; the other methods do nothing.
  - `UnavailableInstaller`: no last update; `Prepare` throws an `UpdateException`.
  - `UpdateModule.Config(IServiceCollection services, Version appVersion, Installation? installation, bool isFirstStart, string databaseDirectory)`: singletons for everything above, `TimeProvider.System`, `IReleaseSource` with its own `HttpClient` with infinite timeout (the source has its own limits), `UpdateInstaller` only with an installation. Register `ServerRestart` and `InstallationStartUp` as concrete singletons and forward the interface and the hosted service to them. Free space through `DriveInfo` of the path root; `long.MaxValue` for network paths.
  - `DataModule.GetDirectory(string? databaseDirectory)`: the full configured path, or `DataOperationManager.DatabaseDic` if none is configured.
  - Additional test `FirstStartIsReadyOnlyAfterItsConfirmation`: with a pending update in an `UpdateTestDirectory`, `IsReady` is false before `StartedAsync` and true afterwards, and the state names the new version as active. Second test `UnconfirmedVersionDoesNotBecomeReady`: with a stored `Failure`, `StartedAsync` throws and `IsReady` stays false.
- **Critical code:** end of `Install`:
  ```csharp
  _isInstalling = true;
  _status.OnNext(_status.Value with { Step = UpdateStep.Downloading, Progress = 0, InstallError = null });
  _ = Task.Run(() => Run(release));
  return Task.FromResult<ErrorMessage?>(null);
  ```
  Body of `StartedAsync`; it runs after the web server listens, and an exception must end the program:
  ```csharp
  if(installation is null || installer is null) return;

  if(isFirstStart)
  {
      UpdateStartup.Confirm(installation, new InstallationStateFile(installation.RootDirectory), timeProvider.GetUtcNow());
      _isReady = true;
      logger.LogInformation(new EventId(7000, "UpdateConfirmed"), "Version {Version} is ready for the first time", installation.Version);
  }

  await installer.CleanUp().ConfigureAwait(false);
  ```
- **Run:** Core tests. **Expected:** 275 passed.

### [x] Step 8: Connect the client

- **Files:** `EventApi.cs`, `UpdateManagerApi.cs`, `ClientCoreConfig.cs` (modify) in `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/`
- **Follow the pattern in:** `OrderMailSettings` in `EventApi`; `OrderMailManagerApi`
- **Change:** `EventApi` reads `connection.UpdateStatus` with `ReadValue` into a `ReplaySubject<UpdateStatus>(1)`. `UpdateManagerApi` forwards `Status`, `Check` and `Install`; status 422 becomes the returned `ErrorMessage`, other errors escape. Register `IUpdateManagerApi` for `api/update-manager` and `IUpdateManager` as scoped.
- **Run:** Hosting tests. **Expected:** 13 failed: 5 in `StartScriptTests`, 8 in `UpdateApiTests`.

### [x] Step 9: Connect host and start script

- **Files:** `Program.cs`, `Logging.cs`, `Services/EventsApiHelper.cs`, `CelloManager.UI.Hosting.csproj` (modify), `UpdateStart.cs`, `Services/UpdateManagerApi.cs` (create) in the host project; `scripts/deployment/CelloManager starten.cmd` (modify)
- **Read first:** `StartScriptTests.cs`, `UpdateApiTests.cs`, `Services/OrderMailManagerApi.cs`
- **Change:**
  - `UpdateStart` (public static): `AddInstallationSettings(ConfigurationManager, Installation)` as below. `Task<int?> Run(StartMode mode, Installation? installation, string? databaseDirectory, string[] args)` returns null for `Normal` and `FirstStart`; for `Refuse` it writes to the error output that the update is not finished and the script must be used, and returns 1; for `Supervise` it runs `UpdateSupervisor` with `DataModule.GetDirectory(databaseDirectory)` and `args`, and an unexpected exception gives a message and 1.
  - During supervision register `SIGINT`, `SIGHUP` and `SIGTERM` with `PosixSignalRegistration` as below. Messages go to `Console.Error`, because the script hides the standard output, and are appended with the time to `Log\update.txt`; a failure of the file is ignored.
  - `Program.cs`: beginning as below, before any service. After `AddBackEndServices` call `UpdateModule.Config` with the version of the `Program` assembly, `mode == StartMode.FirstStart` and `DataModule.GetDirectory(...)`. Resolve `ServerRestart` and `InstallationStartUp` after `Build()`. Add the 503 middleware after `CrossSiteProtectionMiddleware`. Static files and the rewritten `index.html` get `Cache-Control: no-cache`. Register the endpoints. The last line returns `UpdateStartup.RestartExitCode` if `restart.IsRequested`, otherwise 0.
  - `Logging.ConfigurateLogger(ILoggingBuilder, string logDirectory)`: path `<logDirectory>\log.txt`; the caller passes `installation?.LogDirectory ?? "Log"`.
  - `Services/UpdateManagerApi`: below `/api/update-manager` only `POST /check` (200) and `POST /install` (200 or 422 with `ErrorMessage`), without any parameter.
  - `EventsApiHelper`: inject `IUpdateManager` and add `SerializeC(updateManager.Status, SsEventNames.UpdateStatus)`.
  - Host csproj: remove the two `None` items for `README.md` as `LIESMICH.txt` and `scripts\deployment\*`. The release script places these files. Keep the item for the host's own `README.md`.
  - Start script: replace the `cd` block with the first snippet; delete the line `if not exist "CelloManager.UI.Hosting.exe" goto missing`; replace everything from the line `rem The console log would hide the address` up to the line before `:running` with the second snippet. The other lines stay.
- **Critical code:** beginning of `Program.cs`, replacing the creation of `builder`:
  ```csharp
  Installation? installation = Installation.Detect(AppContext.BaseDirectory, Environment.GetEnvironmentVariable(Installation.StartScriptVariable));

  // The working directory is the folder of the start script, but the web files belong to the version.
  WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = installation?.GetVersionDirectory(installation.Version) });
  if(installation is not null)
  {
      UpdateStart.AddInstallationSettings(builder.Configuration, installation);
  }

  // Must come before the services: registering them already uses the database folder.
  StartMode mode = UpdateStartup.Decide(installation, installation is null ? null : new InstallationStateFile(installation.RootDirectory).Read(), Environment.GetEnvironmentVariable(Installation.FirstStartVariable));
  if(await UpdateStart.Run(mode, installation, builder.Configuration["DatabaseDirectory"], args).ConfigureAwait(false) is { } exitCode)
  {
      return exitCode;
  }
  ```
  Middleware:
  ```csharp
  // Data accepted before the first start is confirmed would be lost by the way back to the previous version.
  app.Use((context, next) =>
          {
              if(startUp.IsReady) return next(context);

              context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
              return Task.CompletedTask;
          });
  ```
  `AddInstallationSettings`; the position keeps environment variables and arguments stronger:
  ```csharp
  JsonConfigurationSource source = new() { Path = Path.GetFileName(installation.SettingsFile), Optional = true };
  source.FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(installation.RootDirectory);
  int index = configuration.Sources.Select((item, position) => item is JsonConfigurationSource ? position + 1 : 0).Max();
  configuration.Sources.Insert(index, source);
  ```
  Signals (local function, used by all three registrations):
  ```csharp
  // The new version receives the same signal and ends in an orderly way; this program waits for it.
  void Stop(PosixSignalContext context)
  {
      context.Cancel = true;
      stopping.Cancel();
  }
  ```
  Start script, first snippet:
  ```bat
  rem The settings and the log are located in this folder, the program in Versionen\<number>.
  cd /d "%~dp0"
  rem Raise this number only if a new version cannot run with an older copy of this file.
  set "CELLOMANAGER_STARTSKRIPT=1"
  ```
  Start script, second snippet:
  ```bat
  :start
  rem The first line of the file names the active version; an update changes it.
  set "VERSION="
  if exist "Versionen\aktiv.txt" set /p VERSION=<"Versionen\aktiv.txt"
  if not defined VERSION goto missing
  if not exist "Versionen\%VERSION%\CelloManager.UI.Hosting.exe" goto missing
  rem The console log would hide the address; the same entries are in the Log folder.
  "Versionen\%VERSION%\CelloManager.UI.Hosting.exe" --urls=http://0.0.0.0:5000 %* >nul
  rem 10 asks for a start of the active version, for example after an update.
  if "%errorlevel%"=="10" goto start
  rem A crash gives a negative exit code, which "if errorlevel 1" would miss.
  if "%errorlevel%"=="0" exit /b 0

  echo.
  echo   FEHLER: CelloManager wurde unerwartet beendet.
  echo   Vielleicht verwendet ein anderes Programm den Port 5000.
  echo   Einzelheiten stehen in der neuesten Datei im Ordner "Log".
  echo   Sicherungen vor Updates liegen bei den Daten im Ordner "Sicherungen",
  echo   normalerweise unter %%APPDATA%%\Tauron\CelloManager\Sicherungen.
  echo.
  pause
  exit /b 1

  :missing
  echo.
  echo   FEHLER: Das Programm fehlt im Ordner "Versionen".
  echo   Bitte das ZIP mit "Alle extrahieren" vollstaendig entpacken.
  echo.
  pause
  exit /b 1
  ```
- **Do not:** use `ProcessPath` or the working directory to find the version; put non-ASCII characters into the script; move the `Supervise` decision behind `AddBackEndServices`, which already uses the database folder.
- **Run:** Hosting tests. **Expected:** 192 passed, 0 skipped. Afterwards `Get-Process CelloManager.UI.Hosting -ErrorAction SilentlyContinue` prints nothing.

### [x] Step 10: Build the user interface

- **Files:** all files of `NewUI/CelloManager.UI/` named in the scope
- **Read first:** `UpdatePanelTests.cs`, `UpdateNoticeTests.cs`, `Components/OrderMailSettingsPanel.razor`, the delete dialog in `Components/FoilEditorPanel.razor`, `IPageReloader.cs`
- **Change, tab:**
  - `OptionsViewModel.UpdateTab = "update"`, in `Tabs` and in `Options.razor` (label `Aktualisierung`, `FlarePaper` like the neighbors) directly before the messages.
  - `UpdateViewModel(ErrorDispatcher, IUpdateManager)`: `Status` by `ToProperty`; `IsConfirmationOpen`; `Rejection` (message returned by `Install`, cleared when asking again); commands `Check`, `Ask`, `Cancel`, `Confirm`. `Check` and `Confirm` catch exceptions and send them to the `ErrorDispatcher`. Derived texts are properties of the view model; times are local, `dd.MM.yyyy HH:mm`.
  - `UpdatePanel`, from top to bottom: `Installierte Version: <v>`; `Letzte Prüfung: <time>` or `Noch nicht geprüft`; result of the last update (success or error alert: `Version <v> wurde am <time> erfolgreich installiert.` or `Das Update auf Version <v> ist am <time> fehlgeschlagen. <reason> CelloManager läuft mit der vorherigen Version und den Daten von vor dem Update.`); warning `Die letzte Prüfung ist fehlgeschlagen. <reason>`; `CelloManager ist auf dem neuesten Stand.` only after a successful check without a new version; running step with `FlareProgressLinear` (value only while downloading, `aria-label`); error of the installation or rejection; `Version <v> vom <date> ist verfügbar.`, the explanation of an obstacle, and the notes in a `FlareText` with `white-space: pre-line; overflow-wrap: anywhere`.
  - Buttons: `Jetzt prüfen` always; `Jetzt aktualisieren` only if a release is available without an obstacle and no step runs, also after a failed update; with an obstacle instead the link `Zum Download` to `PageUrl` in a new tab.
  - The dialog `CelloManager aktualisieren?` says that CelloManager is shortly not reachable for everybody and unsaved input is lost in all browsers. Buttons `Abbrechen` and `Aktualisieren`; Escape closes it.
- **Change, notice:**
  - `UpdateStepText.Describe(UpdateStatus)`, used by both view models: `Version <v> wird heruntergeladen (<n> %).`, `Der Download wird geprüft.`, `Die neue Version wird entpackt.`, `CelloManager wird neu gestartet und ist gleich wieder erreichbar.`, otherwise null.
  - `UpdateNoticeViewModel(ErrorDispatcher, IUpdateManager, IPageReloader, ISnackbarService)`: compares every new `InstalledVersion` with the version of its own assembly (three parts), one after the other with `Concat`. An exception goes to the `ErrorDispatcher` and sets `NeedsReload` if the versions differ. Command `Reload`.
  - `UpdateNotice.razor` shows one `FlareAlert`: `NeedsReload` (`Neu laden`), else the running step, else the available version with a button-link `Zur Aktualisierung` to `options/update`, else nothing.
  - `MainLayout`: content as below. Without the outer `FillHeight` stack every page would scroll by the height of the notice.
  - `PageReloader(IJSRuntime)`: loads `./_content/CelloManager.UI/pageReload.js` once and calls `getRememberedVersion`, `remember`, `forget`, `reload`. The module uses the `sessionStorage` key `cellomanager-reloaded-version`; blocked storage gives null or false instead of an exception, and `remember` returns whether the value can be read back.
  - Register both view models and `IPageReloader` as scoped in `CelloManagerUI.Register`.
- **Critical code:** comparison in `UpdateNoticeViewModel`:
  ```csharp
  string? remembered = await _reloader.GetRememberedVersion().ConfigureAwait(true);
  bool isSame = string.Equals(serverVersion, ClientVersion, StringComparison.Ordinal);
  if(isSame)
  {
      NeedsReload = false;
      if(string.Equals(remembered, ClientVersion, StringComparison.Ordinal))
      {
          await _reloader.Forget().ConfigureAwait(true);
          _snackbarService.Show($"CelloManager wurde auf Version {ClientVersion} aktualisiert.", SnackbarSeverity.Success);
      }

      return;
  }

  // Reloading again for the same version would never end.
  if(string.Equals(remembered, serverVersion, StringComparison.Ordinal) || !await _reloader.Remember(serverVersion).ConfigureAwait(true))
  {
      NeedsReload = true;
      return;
  }

  await _reloader.Reload().ConfigureAwait(true);
  ```
  `pageReload.js`; the check for `serviceWorker` is needed because it does not exist over plain HTTP:
  ```js
  export async function reload() {
      try {
          if ('serviceWorker' in navigator) {
              const registrations = await navigator.serviceWorker.getRegistrations();
              await Promise.all(registrations.map(registration => registration.unregister()));
          }
          if ('caches' in globalThis) {
              const names = await caches.keys();
              await Promise.all(names.filter(name => name.startsWith('cellomanager-pwa-')).map(name => caches.delete(name)));
          }
      } catch (error) {
          console.warn('Cached files could not be removed.', error);
      }
      location.reload();
  }
  ```
  Content of `FlareLayoutContent`:
  ```razor
  <FlareStack FillHeight>
      <UpdateNotice/>
      <FlarePaper Elevation="5" Padding="FlareSpacing.Large" FillHeight>
          @Body
      </FlarePaper>
  </FlareStack>
  ```
- **Do not:** render the notes as `MarkupString`; reload when `Remember` returned false.
- **Run:** UI tests, then `dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj`. **Expected:** 221 passed; build without errors and without `RZ10012`.

### [x] Step 11: Release script and documentation

- **Files:** `scripts/New-Release.ps1`, `README.md`, `NewUI/CelloManager.UI.Hosting/README.md`, `CHANGELOG.md`, `AGENTS.md`, `Workflow.md`, `docs/service-specification.md` (modify)
- **Change, `New-Release.ps1`** (plain ASCII, Windows PowerShell 5.1):
  - `$startScriptName = 'CelloManager starten.cmd'` beside `$testProjects`.
  - New `Get-StartScriptNumber`: reads the number from the script with `(?m)^set "CELLOMANAGER_STARTSKRIPT=(\d+)"\r?$`, throws without a match.
  - `Publish-App`: publish to `<app>\Versionen\<version>`; copy the start script and `README.md` as `LIESMICH.txt` to `<app>`; write `Versionen\aktiv.txt` with the version and CRLF through `[IO.File]::WriteAllText` (no BOM). Move the checks for required files (exe, `wwwroot\index.html`, `appsettings.json` in the version folder), version of the exe and absence of `*.db` to a function `Assert-AppContent`.
  - `notes.md` gets an empty line and `<!-- Startskript: <number> -->` at the end.
  - `Test-App([string]$ZipPath, [string]$LogDirectory)`: refuses to run while a `CelloManager.UI.Hosting` process exists; otherwise the code below, then `Smoke test passed.` In `finally`, end the process tree with `taskkill.exe /pid <id> /t /f` and delete the temporary folder.
- **Critical code:** smoke test through the extracted ZIP:
  ```powershell
  $testDirectory = Join-Path ([IO.Path]::GetTempPath()) "cello release $([Guid]::NewGuid().ToString('N'))"
  $databaseDirectory = Join-Path $testDirectory 'Daten'
  $process = $null
  try {
      [IO.Compression.ZipFile]::ExtractToDirectory($ZipPath, $testDirectory)
      $port = Get-FreePort
      $command = "/d /s /c `"`"$testDirectory\$startScriptName`" --DatabaseDirectory=`"$databaseDirectory`" --urls=http://127.0.0.1:$port`""
      $process = Start-Process "$env:SystemRoot\System32\cmd.exe" -ArgumentList $command -PassThru -NoNewWindow `
          -RedirectStandardOutput (Join-Path $LogDirectory 'smoke.log') `
          -RedirectStandardError (Join-Path $LogDirectory 'smoke.err.log')
      $null = $process.Handle
      Wait-ForApp $process "http://127.0.0.1:$port"
  ```
- **Change, `README.md`** (German, plain text, no tables or HTML):
  - Installing: the extracted folder contains `CelloManager starten.cmd`, `LIESMICH.txt` and `Versionen`.
  - "Aktualisieren", three parts. *By click:* notice, tab, confirmation; what happens in the window; backups in `Sicherungen` beside the data, the last three stay; what a failed update means; only when started by the script. *One-time switch from 2.1.0 or older:* stop, save the data, keep an own `appsettings.json`, delete the content of the program folder, extract the new ZIP to the same folder, put the `appsettings.json` **beside** `CelloManager starten.cmd`, start. *By hand:* stop, save the data, extract the ZIP over the folder and replace files, start; there is no automatic backup then.
  - Firewall: the port rule stays valid after updates; if the access stops after an update, repeat step 8 (delete blocking entries `CelloManager.UI.Hosting`).
  - Help: replace the entry for the missing exe with the new text `Das Programm fehlt im Ordner "Versionen"`; add a failed update and how the IT support restores a backup by hand (stop, copy both files from `Sicherungen`, delete `-wal` and `-shm` files). The technical `README.md` is in `Versionen\<number>`.
- **Change, other documents:** host `README.md`: folder structure, contract of `aktiv.txt`, exit code and both variables, start script number and when to raise it, order of the settings, places of `Log` and backups, direct start for tests. `CHANGELOG.md`, `Unveröffentlicht`: `### Wichtige Änderungen` with the new structure and the one-time switch, `### Neu` with the update. `AGENTS.md`: endpoint `/api/update-manager`; `scripts\deployment` is copied by the release script; `StartScriptTests` start real hosts with disposable folders. `Workflow.md`, "Releases", step 4: the marker at the end of the release text must stay. `docs/service-specification.md`: event ids 7000 automatic update.
- **Run:** `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\New-Release.ps1` (several minutes; never with `-Upload`)
- **Expected:** exit code 0, `Smoke test passed.`, `Nothing was uploaded.`; `artifacts\release\v2.1.0\app` contains exactly `CelloManager starten.cmd`, `LIESMICH.txt` and `Versionen` with `2.1.0` and `aktiv.txt`; `notes.md` ends with the marker; no `CelloManager.UI.Hosting` process is left.

### [x] Step 12: Final check and handover

- **Run:** the four test commands; `git diff 856263517e3ce41e72f102403e52389140aa2d2f -- <protected files>`; search for `NotImplementedException` in `NewUI/CelloManager.Core/Logic/Updates` and the client `Core` folder; `git status --short`.
- **Expected:** Services 37, Core 275, UI 221, Hosting 192 passed, none skipped; no difference; no match; only files of the scope and this plan are changed.
- Leave everything uncommitted. Report the changed files, the result of every check, deviations and the open manual checks, then stop.

## Manual checks for the user

The first real update is only possible from the first release with this feature to the next one. Save the data before. Use the HTTP address of the server from a second PC, not only `localhost`.

- [ ] One-time switch from 2.1.0 as described in `LIESMICH.txt`: data, address and own settings are still there.
- [ ] The notice appears on every page; `Zur Aktualisierung` opens the tab. Notice, tab and dialog are usable at about 360 px width, in dark mode and with the keyboard; the dashboard does not scroll because of the notice.
- [ ] Real update with two open browsers: both show the progress, reconnect, reload once and report the success. The folder `Sicherungen` contains a new backup.
- [ ] After the update other PCs still reach the server without a new firewall dialog; the autostart shortcut still works.
- [ ] Close the window during the first start of the new version and start again: the update continues without an error.
- [ ] Bitdefender accepts the script, the download and the new version.
- [ ] Browser on the server PC with the installed app (`localhost`): it shows the new version after the update.

## Handover to the reviewer

Workflow.md phase 6 applies, including `security-review`, because endpoints and path handling change. Check in the diff, because no test covers it: the 503 middleware, the signal handling in `UpdateStart` and that nothing before `UpdateStart.Run` uses the database folder. Set the specification to `implemented`, move this plan to `plans/done/` and merge into `RemanigItems`. Commit message:

```text
Install new versions after one click

The server looks for new releases on GitHub, shows them in every browser and
installs them after a confirmation. Each version has its own folder. The
previous version saves the databases, supervises the first start of the new
one and returns to the old state if it does not become ready.

The release ZIP has a new structure; version 2.1.0 has to be replaced by hand
once, as described in LIESMICH.txt.

Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>
```

If another model implements the plan, name that model in the trailer.

## Completion checklist

- [x] R1 to R9, R20, R21: Core, UI and Hosting tests
- [x] R10 to R13, R15 to R18 and the failure cases: Core tests and `StartScriptTests` without skipped tests
- [x] R14: `New-Release.ps1` without `-Upload`
- [ ] R19: UI and Hosting tests; real browsers manually
- [ ] R22: port by `StartScriptTests`; firewall, autostart and rights manually
- [x] R23: `README.md` reviewed against step 11
- [x] Protected tests unchanged, no stub left, nothing outside the scope changed

## Result of the review

The protected tests are unchanged. The review corrected four problems that the acceptance tests did not cover, each with a new test (Core now has 280 tests):

- The supervisor remembers the confirmation; replacing `aktiv.txt` by hand while the confirmed version runs restores nothing any more (`UpdateSupervisorReplacedStateTests`).
- Only the active version removes old versions (`UpdateInstallerSafetyTests`).
- The space check includes the second copy of the databases that the way back needs (`UpdateInstallerSafetyTests`).
- The tab shows the result of the update that was just confirmed instead of the one before (`InstallationStartUpTests`).

Closing the window was measured with a disposable installation. Windows ends the server and the supervisor at once, as it did with a single server before this change. During the first start the update stays pending and continues at the next start with the same backup.
