# Linux release with automatic update

- **Status:** ready
- **Recommended implementer:** Opus, because step 3 (signals before and during the database migration) and step 7 (a release workflow that publishes to users and cannot be run before the merge) concern data safety and are covered by tests only partly.
- **Goal:** every release also contains a ZIP for Linux. The server runs there in a terminal or as a systemd service of the user and updates itself after one click, like on Windows.
- **Specification:** [docs/features/auto-update.md](../../docs/features/auto-update.md), R24 to R35 and all rows and items marked `(approved)`

## Design in short

- `ServerPlatform` names what differs between the systems: runtime, executable, start script and how its number is read. `ServerPlatform.Current` is the system of the process; everything testable gets the platform passed in.
- **Number of the start script for Linux:** in the *label* of the ZIP on GitHub, `CelloManager-X-linux-x64.zip (Startskript N)`. The notes keep only the Windows marker: installed Windows versions remove just this one marker and would show another one to their users. If the label is lost, the number counts as 0 and the check of the unpacked script still refuses the update.
- **Signals (R30):** the start script runs the server in the background, because a shell handles signals only while it waits. It turns INT, TERM, HUP and QUIT into one SIGTERM to the server and waits for its end. The host registers all four signals in its first line. The supervisor passes the stop on to the version that it started.
- **Why the first line:** the host handles signals only after `builder.Build()`, but registering the services already migrates `tasks.db`. Ending the program by the signal at that moment leaves a row in `__EFMigrationsLock`, and every later start then hangs. This was reproduced in WSL and is gone with `StopSignals`.
- **Running server (R27):** `/proc` is searched for a process of any user whose first argument ends with `/CelloManager.UI.Hosting`. A second start ends with 0, in the service with 1, because the service would otherwise look as if it ran the server.
- **libicu (R28)** is searched only after the program was aborted (134). An unusual place of the library therefore never prevents a start.
- **Service:** `KillMode=mixed` sends the signal only to the script, `TimeoutStopSec=90` leaves time to store everything, `Restart=no`. Exit code 1 makes the service `failed`; messages go to the journal because the script writes them to the error output.
- **Release (R24):** Windows builds both ZIPs. Each check writes `<zip>.checked` with the SHA-256 of the checked file. `Publish-Release` uploads both ZIPs with one `gh release create`, and only if both proofs match. gh creates a draft first and publishes it after all uploads.

## Acceptance criteria

| Requirement | Criterion | Check |
| --- | --- | --- |
| R24 | Every release has one ZIP for Windows and one for Linux (x64); both or none are published; each was started and checked on its system before | `New-Release.ps1` without `-Upload` (step 6), guards of `Publish-Release` (step 6), first run of the workflow (open) |
| R25 | The server offers only the ZIP of its own system; installed Windows versions find new versions as before | `ReleaseForLinuxTests`, `UpdateInstallerPlatformTests.PackageOfTheOtherSystemIsRejected`, unchanged `GitHubReleaseSourceTests` |
| R26 | The Linux ZIP has the structure of R14 with `cellomanager-starten.sh` and a service template; `sh cellomanager-starten.sh` works without changing permissions | `Test-LinuxRelease.sh`, `LinuxStartScriptTests` (`starts-active-version`), `InstalledProgramCanBeExecuted` (Linux) |
| R27 | The script shows the addresses, listens on port 5000 of the network, passes arguments on, starts no second server and never waits for input | `LinuxStartScriptTests`: `starts-active-version`, `second-start`, `unrelated-programs`, `reports-a-missing-program` |
| R28 | Missing `libicu` is named with a reference to the guide, and the script ends | `names-missing-libicu`, `reports-a-failure-once`, `Test-LinuxRelease.sh` on a system without libicu |
| R29 | Terminal or service of the installing user; starts after booting without a login; the update works in both, and the service stays active throughout | `ServiceBelongsToTheUserAndNeverRestartsItself`, `restarts-after-an-update`, `Test-LinuxRelease.sh`; service check below |
| R30 | Ctrl+C, a closed terminal and stopping the service store accepted changes and leave no process; an unconfirmed update continues at the next start | `signal-TERM`, `signal-HUP`, `ctrl-c`, `does-not-restart-while-stopping`, `UpdateSupervisorStopTests`, `VersionLauncherTests` (Linux), `Test-LinuxRelease.sh` |
| R31 | Installing an update needs no administrator rights | Design: only the program folder is written; Core tests pass as an ordinary Linux user |
| R32 | Messages name the start script of the server's system, not of the browser's | `UpdateManagerPlatformTests`, `UpdatePanelTests.ObstacleNamesTheStartScriptOfTheServer`, `UpdateStatusSerializationTests` |
| R33 | Free space is checked on the file systems of program and data | `FolderSpaceTests`, `SpaceIsCheckedOnTheFileSystemsOfProgramAndData` |
| R34 | A newer start script on one system does not block the click on the other | `EverySystemFindsItsOwnPackageAndNumber`, `NumberForLinuxComesFromTheLabel`, `PackageForLinuxWithANewerStartScriptIsRejected` |
| R35 | `LIESMICH.txt` describes installation, start, service, backup and update on Linux | Review of step 8 |
| Case: libicu missing | Clear message and end; in the service it is in the journal | R28; service check below |
| Case: script called while the service runs | No second server; the address is shown | `second-start` |
| Case: service stopped during the first start of a version | The update stays pending and continues | `StopDuringTheFirstStartLeavesTheUpdatePending`, `Test-LinuxRelease.sh` |
| Case: program folder of another user | Cancelled before the restart with a message about write permission | Existing `UpdateInstallerTests.WriteProtectionIsReported`; at the start `reports-a-foreign-folder` |
| Case: both versions fail | Service `failed`, no restart by itself | `Restart=no`, `reports-a-failure-once`, last part of `Test-LinuxRelease.sh` |
| Data | Data is in `~/.config/Tauron/CelloManager`, also if `~/.config` does not exist yet | `DataFolderTests` (Linux) |

## Scope

Create: `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/StopSignals.cs`, `scripts/deployment/cellomanager-starten.sh`, `scripts/deployment/cellomanager.service`.

Change: in `Src/CelloManager.Core/Logic/Updates` the files `ServerPlatform.cs`, `FolderSpace.cs`, `GitHubReleaseSource.cs`, `Installation.cs`, `UpdateInstaller.cs`, `UpdateManager.cs`, `UpdateModule.cs`, `UpdateSupervisor.cs`, `VersionLauncher.cs`; `Src/CelloManager.Core/Logic/Foil/ImportFileResolver.cs`; `Src/CelloManager.Data/DataOperationManager.cs`; `Program.cs` and `UpdateStart.cs` of the host; `Src/CelloManager.UI/ViewModels/Updates/UpdateViewModel.cs`; `scripts/New-Release.ps1`; `.github/workflows/release.yml`; the documents of step 8.

Unchanged: `CelloManager starten.cmd` and its number 1, the format of `aktiv.txt`, exit code 10, the Windows marker in the notes, the version in `Directory.Build.props`.

## Assumptions and blockers

- Confirmed in WSL (Ubuntu, x64) with a trial implementation: everything in "Design in short" except the workflow; also 46 stops at different moments of the first start, about 2100 bookings during a closed terminal and Ctrl+C without a loss, and the service with start, stop, interrupted and continued update.
- Confirmed: ZIPs made by `ZipFile.CreateFromDirectory` in Windows PowerShell contain backslashes, which are part of the file name on Linux.
- Confirmed: `Environment.GetFolderPath` returns an empty string on Linux if the folder does not exist.
- Assumption: GitHub returns the display label of `gh release create file#label` in the field `label` of the asset (documented by gh and the GitHub API, not tried because nothing may be published).
- Local releases need WSL with a distribution that has `curl` and `python3` or `unzip`. If libicu is missing there, `Test-LinuxRelease.sh` borrows it with `apt-get download` without installing it.
- No blocking unknowns.

## Rules for this task

- Never open, replace or migrate a real user database (`%APPDATA%\Tauron\CelloManager`, `%LOCALAPPDATA%\Tauron\CelloManager\App.db`, `~/.config/Tauron/CelloManager`). Never start the host or a start script, on Windows or in WSL, without an explicit `--DatabaseDirectory` with a disposable folder.
- `StartScriptTests` and some cases of `LinuxStartScriptTests` are skipped while another CelloManager runs. A skipped test does not count as passed. Never end a CelloManager that you did not start; report it.
- Do not change anything on GitHub, never use `New-Release.ps1 -Upload` and do not start a workflow. Do not install packages in WSL, use `sudo` there or leave a service behind.
- Everything must work over plain HTTP from another machine.
- Constructor injection, functions under 40 lines, file-scoped namespaces, nullable enabled. Every C# test file starts with `// ReSharper disable All`.
- Code, comments and commit messages in English; texts for users, `README.md`, `CHANGELOG.md` and feature specifications in German with real umlauts. The shell script and the service are plain ASCII and use "ue" and so on.
- `*.sh` and `*.service` have LF line ends (`.gitattributes` is already prepared).
- Do not commit, merge, push or move the plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- Task branch `task/linux-auto-update`, base branch `develop`, commit `5c34b1d60c92251542ab1593865c4ee166822007`.
- Protected: every test file of that commit and `scripts/Test-LinuxRelease.sh`. New files in `Src/CelloManager.Core.Tests/Updates`: `DataFolderTests.cs`, `FolderSpaceTests.cs`, `LinuxStartScriptTests.cs`, `linux-start-script-tests.sh`, `ReleaseForLinuxTests.cs`, `RepositoryFile.cs`, `ServerPlatformTests.cs`, `UpdateInstallerPlatformTests.cs`, `UpdateManagerPlatformTests.cs`, `UpdateSupervisorStopTests.cs`, `VersionLauncherTests.cs`.
- Commands, from the repository root:

```powershell
dotnet test --project .\Src\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
dotnet test --project .\Src\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj
dotnet test --project .\Src\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
dotnet test --project .\Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
```

| Project | Total | Failing before | Failing after | Skipped on Windows |
| --- | --- | --- | --- | --- |
| Core | 402 | 48 | 0 | 6 (Linux only) |
| Services | 42 | 0 | 0 | 0 |
| UI | 285 | 1 (`ObstacleNamesTheStartScriptOfTheServer`) | 0 | 0 |
| Hosting | 248 | 0 | 0 | 0 |

- Expected failures before: `NotImplementedException` of the stubs, the missing files of step 5, and a timeout after 20 seconds in `UpdateSupervisorStopTests`.
- Regression guards that already pass: `ImpossibleBackupKeepsThePreviousVersion`, the Windows case of `StartScriptOfTheServerIsNamed`, both new tests in `UpdateStatusSerializationTests`.
- On Linux the Core tests give 402 total, 0 failed and up to 21 skipped. They run there only in the workflow; `LinuxStartScriptTests` run on Windows through WSL.

## Preflight

- `git branch --show-current` prints `task/linux-auto-update`; `git status --short` prints nothing.
- `git diff 5c34b1d60c92251542ab1593865c4ee166822007 -- Src scripts .gitattributes` prints nothing.
- `Get-Process CelloManager.UI.Hosting -ErrorAction SilentlyContinue` prints nothing; otherwise stop and report.
- `wsl --exec sh -c "command -v curl && command -v python3"` prints two paths; otherwise stop and report.
- The four commands give the numbers above.

## Steps

All projects compile after every step. The numbers of failing Core tests were measured by replaying the steps.

### [x] Step 1: Know the system of the server

- **Files:** `ServerPlatform.cs`, `GitHubReleaseSource.cs`, `Installation.cs`, `UpdateInstaller.cs`, `UpdateManager.cs`, `VersionLauncher.cs` in `Src/CelloManager.Core/Logic/Updates` (modify); `UpdateStart.cs` of the host (modify)
- **Change:**
  - `ServerPlatform`: fill the stub. The private constructor takes runtime, executable name, start script name and the pattern of the number. Windows: `win-x64`, `CelloManager.UI.Hosting.exe`, `CelloManager starten.cmd` and the pattern that `UpdateInstaller.StartScriptPattern` has now. Linux: `linux-x64`, `CelloManager.UI.Hosting`, `cellomanager-starten.sh` and the pattern below. `ReadScriptNumber` returns null without a match.
  - `Installation`: remove the constants `ExecutableName` and `StartScriptName`. `UpdateInstaller.CheckContent`, `UpdateManager` and the ZIP name in `GitHubReleaseSource.Convert` use `platform`; `VersionLauncher.Start` and the message in `UpdateStart.Run` use `ServerPlatform.Current`. `UpdateInstaller` loses its own pattern.
  - `UpdateManager`: the first `UpdateStatus` gets `StartScriptName: platform.StartScriptName`.
  - `GitHubReleaseSource`: `GitHubAsset` gets `string? Label`. On Windows the number comes from the marker in the notes as before, on Linux only from the label; without a match it is 0. Say in a comment why Linux does not use the notes.
  - `UpdateInstaller.CheckSpace`: call `space` once per folder. Program and databases share the space if `FileSystem` is equal; this replaces the comparison of the path roots.
  - `UpdateInstaller`: between `CheckContent` and `Switch`, add execution for user, group and others to the executable of the new version with `File.SetUnixFileMode`, except on Windows.
- **Critical code:**
  ```csharp
  [GeneratedRegex(@"^CELLOMANAGER_STARTSKRIPT=(\d{1,6})\s*$", RegexOptions.Multiline, 1000)]
  [GeneratedRegex(@"\(Startskript (\d{1,6})\)\s*\z", RegexOptions.None, 1000)]
  ```
- **Do not:** add a second marker to the notes; version 3.0.0 would show it to the users.
- **Run:** the Core command
- **Expected:** 25 failures: `FolderSpaceTests` (3), `LinuxStartScriptTests` (14), `UpdateSupervisorStopTests` (4), and in `ServerPlatformTests` the 4 results that need the files of step 5. No warning CS9113 any more.

### [x] Step 2: Measure the real file systems and find the data folder

- **Files:** `FolderSpace.cs`, `UpdateModule.cs` in `Src/CelloManager.Core/Logic/Updates`, `Src/CelloManager.Data/DataOperationManager.cs`, `Src/CelloManager.Core/Logic/Foil/ImportFileResolver.cs` (modify)
- **Change:**
  - `FolderSpace.Measure` on Windows: identified by the upper-case path root; free space like `UpdateModule.GetFreeSpace` now, including `long.MaxValue` for network paths.
  - On Linux: go up to the nearest existing folder, because `DriveInfo` throws for a missing one, then use the code below. Two file systems with the same format and size count as one; this only makes the check stricter.
  - `UpdateModule` passes `FolderSpace.Measure`; `GetFreeSpace` is removed.
  - `DataOperationManager.DatabaseDic` and `ImportFileResolver.DefaultDirectory`: pass `Environment.SpecialFolderOption.DoNotVerify` to `Environment.GetFolderPath`. Without it the databases of a new Linux user would end up in the program folder.
- **Critical code:**
  ```csharp
  DriveInfo drive = new(path);
  return new FolderSpace($"{drive.DriveFormat} {drive.TotalSize}", drive.AvailableFreeSpace);
  ```
- **Run:** the Core command
- **Expected:** 22 failures; `FolderSpaceTests` pass.

### [x] Step 3: End in an orderly way at any moment

- **Files:** `VersionLauncher.cs`, `UpdateSupervisor.cs` in `Src/CelloManager.Core/Logic/Updates`, `Program.cs`, `UpdateStart.cs` of the host (modify), `StopSignals.cs` of the host (create)
- **Change:**
  - `VersionLauncher`, `Stop()`: nothing on Windows, where the system informs all programs of the window. Otherwise `_process.Signal(PosixSignal.SIGTERM)`; ignore the `InvalidOperationException` of a program that has already ended.
  - `UpdateSupervisor.StartAndWatch`: register `process.Stop` as shown. A stop that arrived before the registration is passed on at once.
  - `StopSignals`: `sealed`, `IDisposable`, property `CancellationToken Token`. The constructor registers SIGHUP, SIGINT, SIGQUIT and SIGTERM with `PosixSignalRegistration`, on Windows none. The handler sets `context.Cancel = true` and cancels the source. `Dispose` disposes the registrations but not the source, because a second signal may still be on its way. The comment names the reason from "Design in short".
  - `UpdateStart.Run` and `Supervise` get `CancellationToken stopSignal` as last parameter; `stopping` becomes a source linked to it. `Report` writes `update.txt` first and then the error output, ignoring an `IOException` there: after the terminal was closed the message must still reach the file.
  - `Program.cs`: `StopSignals` in the very first line, its token as last argument of `UpdateStart.Run`, and the end as shown.
- **Critical code:**
  ```csharp
  using (process)
  using (stopping.Register(process.Stop))
  ```
  ```csharp
  using StopSignals signals = new();
  ```
  ```csharp
  // Kept, because the application is disposed before the end of the start is handled.
  IHostApplicationLifetime lifetime = app.Lifetime;
  using CancellationTokenRegistration stopping = signals.Token.Register(lifetime.StopApplication);
  try
  {
      await app.RunAsync().ConfigureAwait(false);
  }
  catch (OperationCanceledException) when (lifetime.ApplicationStopping.IsCancellationRequested)
  {
      // Ended before the web server was listening, so nothing was accepted yet.
  }
  ```
- **Do not:** read `app.Lifetime` in the filter; the host is disposed there, the filter fails and the program aborts with 134. Do not move `StopSignals` behind the registration of the services.
- **Run:** the Core and the Hosting command
- **Expected:** Core 18 failures (`LinuxStartScriptTests` and 4 in `ServerPlatformTests`); Hosting 248 passed, none skipped.

### [x] Step 4: Name the start script of the server in the browser

- **Files:** `Src/CelloManager.UI/ViewModels/Updates/UpdateViewModel.cs` (modify)
- **Change:** the text for `UpdateObstacle.NotStartedByScript` in `ObstacleText` contains `Status.StartScriptName` instead of the fixed name.
- **Do not:** use `ServerPlatform` or `OperatingSystem` in the user interface; it may run in a browser on another system.
- **Run:** the UI command
- **Expected:** 285 passed.

### [x] Step 5: Start script and service for Linux

- **Files:** `scripts/deployment/cellomanager-starten.sh`, `scripts/deployment/cellomanager.service` (create)
- **Read first:** `scripts/deployment/CelloManager starten.cmd`, `Src/CelloManager.Core.Tests/Updates/linux-start-script-tests.sh`
- **Change:** a POSIX `sh` script (no bash features, plain ASCII, LF, errors to the error output, never reads input). In this order:
  1. Comment as in the batch file, including the warning about `--DatabaseDirectory`. `CELLOMANAGER_STARTSKRIPT=1` on a line of its own, then `export`.
  2. `name='CelloManager.UI.Hosting'`, `code=0`, and empty `child`, `stopping`, `interrupted`; then the functions below and `fail`, which prints an empty line, each argument indented by two spaces and an empty line to the error output and exits with 1.
  3. Resolve the script with `readlink -f -- "$0"` (it may be started through a link), `unset CDPATH`, change to its folder. `computer` is `uname -n` up to the first dot, because the host rejects the longer name.
  4. If `is_running`: `CelloManager ist bereits gestartet.`, `Adresse an diesem PC:  http://localhost:5000` and `An anderen Rechnern:   http://$computer:5000`; exit 1 if `CELLOMANAGER_DIENST` is set, otherwise 0.
  5. `trap stop INT TERM HUP QUIT`. Then the start message and both addresses as in the batch file, with `$computer` as the name. Without `CELLOMANAGER_DIENST` also `Dieses Terminal bitte offen lassen, solange CelloManager gebraucht wird.` and `Zum Beenden Strg+C druecken.`
  6. The loop below. A missing version or program: `fail` with `FEHLER: Das Programm fehlt im Ordner "Versionen".` and `Bitte das ZIP vollstaendig entpacken.` If the program is not executable and `chmod u+x` fails: `fail` with `FEHLER: Das Programm darf nicht ausgefuehrt werden.` and `Bitte CelloManager mit dem Benutzer starten, dem dieser Ordner gehoert.`
  7. Code 0: exit 0. While stopping, also 10, 129, 130, 131 and 143: exit 0.
  8. Code 134 and `is_libicu_missing`: `fail` with `FEHLER: Die Systembibliothek "libicu" fehlt.` and `Bitte libicu installieren, wie in LIESMICH.txt im Abschnitt "Linux" beschrieben.`
  9. Everything else: `fail` with the messages of the batch file (unexpected end, port 5000, folder `Log`, folder `Sicherungen`), with `~/.config/Tauron/CelloManager/Sicherungen` as the usual place.
- **Critical code:**
  ```sh
  stop() {
      stopping=1
      interrupted=1
      [ -z "$child" ] || kill -TERM "$child" 2>/dev/null
  }

  # The kernel cuts the name in "comm" after 15 characters; the first argument has the complete path.
  is_running() {
      for process in /proc/[0-9]*; do
          short=
          { read -r short < "$process/comm"; } 2>/dev/null
          [ "$short" = 'CelloManager.UI' ] || continue
          path=$( { tr '\000' '\n' < "$process/cmdline" | head -n 1; } 2>/dev/null)
          [ "${path##*/}" = "$name" ] && return 0
      done
      return 1
  }

  # Only called after the program was aborted, so an unusual place of the library never prevents a start.
  is_libicu_missing() {
      PATH="$PATH:/sbin:/usr/sbin" ldconfig -p 2>/dev/null | grep -q 'libicuuc\.so\.' && return 1
      directories="$LD_LIBRARY_PATH:/lib64:/usr/lib64:/usr/local/lib:/lib:/usr/lib:/usr/lib/x86_64-linux-gnu"
      old_ifs=$IFS
      IFS=:
      for directory in $directories; do
          for file in "$directory"/libicuuc.so.*; do
              [ -e "$file" ] && { IFS=$old_ifs; return 1; }
          done
      done
      IFS=$old_ifs
      return 0
  }

  # Background programs ignore Ctrl+C, so the server ends only through stop.
  run_server() {
      "$program" --urls=http://0.0.0.0:5000 "$@" >/dev/null &
      child=$!
      # A signal may have arrived before the number of the process was known.
      [ -z "$stopping" ] || kill -TERM "$child" 2>/dev/null
      while :; do
          interrupted=
          wait "$child"
          result=$?
          # 127: the signal arrived after the end of the server, whose code is already known.
          [ "$result" -eq 127 ] || code=$result
          [ -n "$interrupted" ] || break
      done
      child=
  }
  ```
  ```sh
  while [ -z "$stopping" ]; do
      # An update changes the first line of the file. It ends with CR LF.
      version=$(head -n 1 Versionen/aktiv.txt 2>/dev/null | tr -cd '0-9.')
      program="Versionen/$version/$name"
  ```
  After the two checks of item 6 the loop ends with:
  ```sh
      run_server "$@"
      # 10 asks for a start of the active version, for example after an update.
      [ "$code" -eq 10 ] || break
  done
  ```
  The service, with a comment that `%h` is the home folder and that the path must be changed for another folder:
  ```ini
  [Unit]
  Description=CelloManager

  [Service]
  ExecStart=/bin/sh "%h/CelloManager/cellomanager-starten.sh"
  Environment=CELLOMANAGER_DIENST=1
  # The script passes the signal on and ends after the server has stored everything.
  KillMode=mixed
  TimeoutStopSec=90
  Restart=no

  [Install]
  WantedBy=default.target
  ```
- **Do not:** use `exec` or start the server in the foreground (signals to the script would be lost); check for libicu before the start; put the list of folders directly into the `for` line, where `sh` does not split it at the colons.
- **Run:** the Core command
- **Expected:** 402 total, 0 failed, 6 skipped. No case of `LinuxStartScriptTests` is skipped, except `names-missing-libicu` if libicu is installed in WSL and `reports-a-foreign-folder` if its default user is not root.

### [x] Step 6: Build and check both ZIPs

- **Files:** `scripts/New-Release.ps1` (modify)
- **Read first:** `scripts/Test-LinuxRelease.sh`
- **Change:**
  - Parameters as shown. `All` does everything on this PC. `Build` tests, builds both ZIPs and checks the one for Windows. `Publish` only uploads what `Build` and the Linux check left in the release folder.
  - `$packages`: one entry each for `win-x64` and `linux-x64` with runtime, executable, files from `scripts\deployment` for the top of the ZIP, start script and the pattern of its number. Linux gets `cellomanager-starten.sh` and `cellomanager.service`. `Get-StartScriptNumber`, `Publish-App` and `Assert-AppContent` take an entry or its values.
  - `Publish-App` publishes to `app-<runtime>` with `-r <runtime>`. For Linux it writes the text files on top with LF; `aktiv.txt` keeps CR LF on both systems. `Assert-AppContent` reads the version from `CelloManager.UI.Hosting.dll`, because the Linux executable has none.
  - `New-Package` as shown.
  - New `Build-Release`: tests, clearing the release folder once, both packages, `notes.md` with the unchanged Windows marker, `commit.txt` with `git rev-parse HEAD`, `Test-App` for Windows. `Test-App` writes `<zip>.checked` (SHA-256) after it has passed.
  - `All` first checks that `wsl.exe` has a distribution with `curl` and otherwise throws `The Linux ZIP is checked in WSL, which needs a distribution with curl.` After `Build-Release` it runs the Linux check as shown; that script writes its own `.checked`.
  - `Publish-Release` requires `Assert-CleanAndPushed`, the same commit as in `commit.txt` and for both ZIPs a `.checked` that equals the current SHA-256 (ignoring case); otherwise it throws and uploads nothing. Then one single `gh release create`.
  - `Assert-UploadAllowed` runs first whenever `-Upload` is set, in every phase. `Build` never uploads. Print name, size and SHA-256 of both ZIPs and `Nothing was uploaded.` as now.
- **Critical code:**
  ```powershell
  param([switch]$Upload, [ValidateSet('All', 'Build', 'Publish')][string]$Phase = 'All')
  ```
  ```powershell
  # ZipFile.CreateFromDirectory writes backslashes in Windows PowerShell, which are part of the file names on Linux.
  $archive = [IO.Compression.ZipFile]::Open($ZipPath, 'Create')
  try {
      foreach ($file in Get-ChildItem -LiteralPath $AppDirectory -Recurse -File) {
          $name = $file.FullName.Substring($AppDirectory.Length + 1).Replace('\', '/')
          $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $name)
      }
  }
  finally {
      $archive.Dispose()
  }
  ```
  ```powershell
  # Relative paths, because WSL sees the drives in another place.
  $path = $ZipPath.Substring($root.Length + 1).Replace('\', '/')
  wsl.exe --cd $root --exec sh scripts/Test-LinuxRelease.sh $path $Version | Out-Host
  Assert-ExitCode 'Test-LinuxRelease.sh'
  ```
  The label, which only the Linux ZIP gets:
  ```powershell
  "$zip#$(Split-Path -Leaf $zip) (Startskript $(Get-StartScriptNumber $package))"
  ```
- **Do not:** use `gh release upload` or two `gh release create` calls; one ZIP could then be public without the other. Load both `System.IO.Compression` and `System.IO.Compression.FileSystem`.
- **Run:** `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\New-Release.ps1` in the background (several minutes)
- **Expected:** exit code 0; the output contains `Smoke test passed.`, `The Linux ZIP has passed all checks.` and `Nothing was uploaded.` The release folder has two ZIPs, each with a `.checked` file.
- **Then:** in a temporary script outside the repository, load only the functions and `$packages` of `New-Release.ps1`, replace `Assert-CleanAndPushed` and `gh` by functions that return the commit of `commit.txt` and print their arguments, and call `Publish-Release`. Expected: one call with both ZIPs and the label; with a changed proof, a missing proof and another commit it throws each time without calling `gh`.

### [x] Step 7: Check each ZIP on its system in GitHub Actions

- **Files:** `.github/workflows/release.yml` (modify)
- **Change:** three jobs instead of one. Triggers, input `upload` and `concurrency` stay. The permission at the top becomes `contents: read`; only `publish` gets `contents: write`.
  - `build` (`windows-latest`, 30 minutes, condition of the current job): checkout of `master` with full history as now. The step `version` sets the outputs below, which the job passes on. If `build` is `true`: SDK as now, the release script as shown with `GH_TOKEN`, then `actions/upload-artifact@v7` named `release` with the ZIPs, `.checked` files, `notes.md` and `commit.txt` from `artifacts/release/v<version>/` and `if-no-files-found: error`.
  - `linux` (`ubuntu-latest`, 30 minutes, needs `build`, if its output `build` is `true`): checkout of exactly the output `commit`, SDK, the Core command with forward slashes, `actions/download-artifact@v8` of `release` to `artifacts/release/v<version>`, `sh scripts/Test-LinuxRelease.sh <Linux ZIP> <version>`, upload of the Linux `.checked` file as artifact `linux-proof` with `if-no-files-found: error`.
  - `publish` (`windows-latest`, 15 minutes, needs both, if the output `upload` is `true`): checkout of `master` with full history, `download-artifact@v8` of all artifacts with `merge-multiple: true` to `artifacts/release/v<version>`, then `.\scripts\New-Release.ps1 -Phase Publish -Upload` with `GH_TOKEN`.
- **Critical code:** in the step `version`, whose `env` has `IS_MANUAL: ${{ github.event_name == 'workflow_dispatch' }}` and `UPLOAD: ${{ github.event_name != 'workflow_dispatch' || inputs.upload }}`:
  ```powershell
  $isNew = -not (git tag --list "v$version")
  $build = "$($isNew -or $env:IS_MANUAL -eq 'true')".ToLowerInvariant()
  "build=$build", "upload=$env:UPLOAD", "commit=$(git rev-parse HEAD)", "version=$version" |
    Out-File -FilePath $env:GITHUB_OUTPUT -Encoding utf8 -Append
  ```
  ```yaml
  run: .\scripts\New-Release.ps1 -Phase Build -Upload:$${{ steps.version.outputs.upload }}
  ```
- **Do not:** use a wildcard for the version in the artifact paths; the artifact would then contain the version folder. Do not add `always()` to a condition: `publish` must be skipped when `build` is skipped or a check fails.
- **Run:** `wsl --exec python3 -c "import yaml; print(list(yaml.safe_load(open('.github/workflows/release.yml', encoding='utf-8'))['jobs']))"`
- **Expected:** `['build', 'linux', 'publish']`. If the module `yaml` is missing, report the check as open.

### [x] Step 8: Documentation

- **Files:** `README.md`, `CHANGELOG.md`, `docs/features/server-operation.md`, `Src/CelloManager.UI.Hosting/README.md`, `AGENTS.md`, `Workflow.md` (modify)
- **Change:**
  - `README.md` stays readable as plain text (no tables, no HTML), in German, addressing the reader with "Sie". The opening and "Was Sie brauchen" mention that Linux is possible and refer to the new section. New section `## Linux` before `## Hilfe bei Problemen`, for a person who knows the terminal, with these parts:
    - Requirements: 64-bit Intel or AMD processor and `libicu`, for example `sudo apt install libicu-dev` (Debian, Ubuntu) or `sudo dnf install libicu` (Fedora).
    - Installation: ZIP ending in `linux-x64.zip`, unpack to `~/CelloManager` as the user who will run it, with `unzip <ZIP> -d ~/CelloManager`.
    - Start with `sh ~/CelloManager/cellomanager-starten.sh`; end with Ctrl+C or by closing the terminal.
    - Service: copy `cellomanager.service` to `~/.config/systemd/user/`; `systemctl --user daemon-reload`; `systemctl --user enable --now cellomanager`; for the start without a login `sudo loginctl enable-linger "$USER"`. Change the path in the file if the folder is another one. Status with `systemctl --user status cellomanager`, messages with `journalctl --user -u cellomanager`, stop with `systemctl --user stop cellomanager`. End a server in the terminal before starting the service.
    - Firewall: port 5000 TCP, for example `sudo ufw allow 5000/tcp`; the warning about the missing login applies here, too.
    - Backup: stop, copy `~/.config/Tauron/CelloManager`, start. Automatic backups are in its folder `Sicherungen`.
    - Update: one click as described above, for terminal and service. By hand: stop, back up, `unzip -o <ZIP> -d ~/CelloManager`, start; after a new `cellomanager.service` copy it again and run `daemon-reload`.
    - No program for moving data between Windows and Linux.
  - `CHANGELOG.md`, `Unveröffentlicht`, `Neu`: CelloManager also runs on Linux, in the terminal or as a service, with the update by one click; reference to the section "Linux" of the guide.
  - `docs/features/server-operation.md`: goal and behavior mention both start scripts; R1 to R4 say what differs on Linux (no window that stays open, the message is in the terminal or the journal); R12 names `~/.config/Tauron/CelloManager`; the case "Ein anderer Windows-Benutzer" applies to every user; "kein Windows-Dienst" stays and the user service on Linux is linked to `auto-update.md`.
  - `Src/CelloManager.UI.Hosting/README.md`: both ZIPs, start scripts and executables in "Run a release ZIP"; in "Contract between versions" `CELLOMANAGER_DIENST` (set by the service template; a second start then ends with 1) and SIGTERM as the request for an orderly end; in "Number of the start script" the label for Linux and that each system has its own number; in "Database location" and the import folder the paths on Linux.
  - `AGENTS.md`: repository map with the shell script, the service template (plain ASCII, LF) and `Test-LinuxRelease.sh`; "Data safety" with `cellomanager-starten.sh`, `~/.config/Tauron/CelloManager` and that `LinuxStartScriptTests` use only small scripts in place of the server.
  - `Workflow.md`, "Releases": both ZIPs and the three jobs; WSL is needed for `New-Release.ps1`; the text `(Startskript N)` in the label of the Linux ZIP must stay, like the marker.
  - Leave `docs/features/auto-update.md` to the reviewer.
- **Run:** `git diff --check`
- **Expected:** no output.

### [x] Step 9: Check everything

- **Run:** `dotnet build .\CelloManager.slnx`, the four test commands, `git diff --stat 5c34b1d60c92251542ab1593865c4ee166822007 -- Src/CelloManager.Core.Tests Src/ColloManager.Services.Tests Src/CelloManager.UI.Tests Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests scripts/Test-LinuxRelease.sh .gitattributes`, and a search for `NotImplementedException` in `Src/CelloManager.Core/Logic/Updates`
- **Expected:** no new warnings; the numbers "Failing after" of the table; the diff and the search print nothing.

## Checks outside the implementer's steps

For the main session, with a ZIP of step 6, disposable folders and a temporary unit that is removed afterwards:

- Service in WSL (`systemctl --user`, unit with `--DatabaseDirectory`): start gives `active`; a second start in a terminal shows the address; stop gives `inactive`, result `success` and no process; a stop during the first start leaves `Pending`, and the next start confirms the version; without libicu `failed` with the message in the journal.
- Tab "Aktualisierung" with the server on Linux, started without the script: names `cellomanager-starten.sh`.

Open until a person does them: start after booting without a login (`enable-linger` changes the system), firewall, access from another machine, other distributions, the first run of the workflow after the merge (`gh workflow run release.yml -f upload=false` from `master` checks everything without publishing), and the label in the GitHub API at the first release.

## Handover to the reviewer

Leave the changes uncommitted, report the changed files and the results, and stop. Workflow.md phase 6 applies, including `security-review`, because the download, the start of programs and the release flow change. Check in the diff, because tests cover it only partly: the order in `Program.cs`, `Publish-Release` and the conditions of the workflow. Then remove the `(approved)` marks in `docs/features/auto-update.md` and move this plan to `plans/done/`. Commit message:

```text
Release CelloManager for Linux with automatic update

Every release contains a second ZIP for 64-bit Linux with a start script and
a template for a systemd user service. The server finds the ZIP of its own
system, checks the free space on the real file systems and names its own
start script in all messages.

Signals end the server in an orderly way from the first moment, because
ending it during the migration of the databases blocked every later start.

Both ZIPs are checked on their system before one of them is published. A
local release now needs WSL.

Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>
```

If another model implements the plan, name that model in the trailer.

## Completion checklist

- [x] R25, R27, R28, R30, R32 to R34 and the failure cases: Core and UI tests without unexpected skips
- [x] R24, R26: `New-Release.ps1` without `-Upload` and the guards of `Publish-Release`
- [ ] R24: first run of the workflow (open until the merge)
- [x] R29, R31: service check in WSL; start after booting manually
- [x] R35: `README.md` reviewed against step 8
- [x] Protected tests unchanged, no stub left, nothing outside the scope changed
