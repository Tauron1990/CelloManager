# Release 2.0.0: changelog, central version and release script

- **Status:** ready
- **Recommended implementer:** Sonnet. The hardest step is one PowerShell script whose order and failure cases are fixed below.

## Context

The user wants a maintained changelog, a raised assembly version and a build uploaded to GitHub as a release. Today there is no changelog, `Release.zip` files have no build script in the repository, and only `CelloManager.Data` has a version (1.7); host and client get the default 1.0.0. Since `v1.7`, 138 commits replaced the Avalonia desktop app with the web host.

**User decisions:** local script (no GitHub Action), version 2.0.0, self-contained `win-x64` ZIP, upload as **draft**; the user publishes it on GitHub.

## Goal and acceptance criteria

1. `CHANGELOG.md` (German, for end users) has a `2.0.0` section and an empty `Unveröffentlicht` section.
2. All assemblies of the app are built as 2.0.0 from one place.
3. `scripts\New-Release.ps1` tests, publishes, zips and smoke-tests; it uploads only with `-Upload`.
4. The script stops with a clear message and uploads nothing if a test fails, the changelog section is missing or empty, the tree is dirty, the branch is not `master`, `HEAD` differs from `origin/master`, or the tag/release exists.
5. Real databases are never opened.
6. GitHub has a draft `v2.0.0` with the ZIP and the changelog section as text.

## Scope

- **Create:** `Directory.Build.props`, `CHANGELOG.md`, `scripts/New-Release.ps1`
- **Modify:** `Reimpl/CelloManager.Data/CelloManager.Data.csproj`, `AGENTS.md`, `Workflow.md`, `NewUI/CelloManager.UI.Hosting/README.md`
- **Out of scope:** version display in the UI, auto update, installer/Windows service, signing, changelog entries for versions before 2.0.0 (link to GitHub releases instead), the PR-comment scenario from `42bb854`.

## Facts

- The host's `Log/log.txt` and content root depend on the working directory, so the program must be started from its own folder. The ZIP is created **before** the smoke test so that it contains no logs.
- Without `--DatabaseDirectory` the published host opens the real databases in `%APPDATA%\Tauron\CelloManager`.
- Without `--urls` the host listens only on localhost; intranet use needs for example `--urls=http://0.0.0.0:5000`.
- The migrations in `Reimpl/CelloManager.Data/Migrations` are unchanged since `v1.7`.
- `artifacts/` is already in `.gitignore`. Installed SDK: 11.0.101. `gh` is signed in.
- GitHub creates the tag of a draft only on publishing, at the `--target` commit; that commit must already be pushed.

## Rules for this task

- Identifiers, comments and commit messages in English; `CHANGELOG.md` in German with correct umlauts.
- Never start the host without `--DatabaseDirectory` pointing to a temporary directory.
- The implementer never uses `-Upload`, pushes, commits, tags or moves the plan. Leave changes uncommitted and report.
- Follow the stop rules below.

**Acceptance tests:** none; build tooling and documentation without a change in application behavior. The four existing test projects must stay green. No task branch.

## Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Preflight

- `git branch --show-current` prints `master`; `git status --short` prints nothing.
- Checked by the planner on 2026-12-30: the publish command from step 3 succeeds (exit code 0, about 199 MB, no database files; many analyzer warnings are normal).

## Steps

### [ ] Step 1: Central version

- **Files:** `Directory.Build.props` (create, repository root), `Reimpl/CelloManager.Data/CelloManager.Data.csproj` (modify)
- **Change:** the props file contains one `PropertyGroup` with `<Version>2.0.0</Version>`. Remove `AssemblyVersion` and `FileVersion` from the Data project; otherwise they override it.
- **Do not:** touch `Reimpl/Extern`; it keeps its own version.
- **Run:** `dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj -c Release`
- **Expected:** exit code 0; `CelloManager.UI.Hosting.dll` and `CelloManager.Data.dll` in the output have file version 2.0.0.0.

### [ ] Step 2: Changelog

- **File:** `CHANGELOG.md` (create, UTF-8)
- **Change:** title `# Changelog`, one sentence with a link to the GitHub releases for versions up to 1.7, then `## [Unveröffentlicht]` (empty) and `## [2.0.0] - 2026-12-30`. Use only the needed headings, in this order: `### Wichtige Änderungen`, `### Neu`, `### Verbessert`, `### Behoben`. Short sentences, no paths of source files, class names or hashes.
- **Content of 2.0.0:**
  - *Wichtige Änderungen:* web app replaces the desktop app and is used in the browser; extract the ZIP and start `CelloManager.UI.Hosting.exe` from its folder; `--urls=http://0.0.0.0:5000` for access from other machines; other host names go into `TrustedHosts`; existing data in `%APPDATA%\Tauron\CelloManager` is used further, back it up first; path imports only from `Dokumente\CelloManager\Import` by default; older versions cannot read the new export.
  - *Neu:* dashboard; foil cards per category with booking by one; editor for foils and prices; order page with delivery note check; order e-mail; import/export with prices; theme selection; message log; live updates in all open browsers.
  - *Verbessert:* imports are checked completely before saving; requests from foreign websites are rejected; lost connections are restored.
  - *Behoben:* simultaneous bookings no longer overwrite each other; simultaneous orders no longer create duplicates.
- **Check:** verify each item against `docs/features/*.md`, the hosting README and the plans in `plans/done`; report items that cannot be confirmed.

### [ ] Step 3: Release script

- **File:** `scripts/New-Release.ps1` (create; ASCII only, because Windows PowerShell 5.1 misreads UTF-8 without BOM)
- **Signature:** `param([switch]$Upload)`; `$ErrorActionPreference = 'Stop'`; works from any directory through `$PSScriptRoot`. Split into functions under 40 lines. Check `$LASTEXITCODE` after every native command and `throw`; do not redirect native stderr.
- **Behavior, in this order:**
  1. Read `Version` from `Directory.Build.props`; require `^\d+\.\d+\.\d+$`. Tag is `v<version>`.
  2. Read `CHANGELOG.md` with `-Encoding UTF8`; take the text between `## [<version>] - <yyyy-MM-dd>` and the next `## [` or the end. Missing or blank: throw.
  3. Only with `-Upload`: `gh auth status`; branch is `master`; `git status --porcelain` is empty; `git fetch origin --tags`; `HEAD` equals `origin/master`; the tag is absent in `git tag --list`; `gh release list --limit 100 --json tagName` does not contain it (this includes drafts).
  4. Run `dotnet build CelloManager.slnx -c Release` once. Then start `dotnet test --project <path> -c Release --no-build` for all four test projects named in `AGENTS.md` at the same time (`Start-Process -PassThru -NoNewWindow`, output redirected to one log file per project below `artifacts\release\<tag>-tests`; read `$process.Handle` right after the start, otherwise PowerShell 5.1 returns no exit code). Wait for all, print each project's result, print the log of every failed project, and throw if any exit code is not 0. Building first is required: parallel builds would write to the same `obj` folders.
  5. Delete only `artifacts\release\<tag>` if present, then publish to its subfolder `app`.
  6. Require the exe, `wwwroot\index.html`, an exe `ProductVersion` starting with the version, and no `*.db` file in the output.
  7. Create `artifacts\release\<tag>\CelloManager-<version>-win-x64.zip` with `[IO.Compression.ZipFile]::CreateFromDirectory`; write the changelog section to `notes.md` with `[IO.File]::WriteAllText` (UTF-8 without BOM).
  8. Smoke test: start the exe with the `app` folder as working directory, a new temporary database directory and a free loopback port. Poll for up to 60 seconds until `/health` and `/` both return 200. In `finally`, stop the process and delete the temporary directory.
  9. With `-Upload`, repeat the clean-tree and `HEAD` checks, then create the draft. Otherwise print the ZIP path, size and SHA-256 and that nothing was uploaded.
- **Critical code:**
  ```powershell
  dotnet publish $hostProject -c Release -r win-x64 --self-contained true -o $appDirectory

  $arguments = @("--DatabaseDirectory=`"$databaseDirectory`"", "--urls=http://127.0.0.1:$port")

  gh release create $tag $zipPath --draft --target $commit --title "Version $version" --notes-file $notesPath
  ```
- **Do not:** push, commit or tag in the script, or publish the release.
- **Run:** `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\New-Release.ps1`
- **Expected:** exit code 0, all tests pass, ZIP exists, "nothing uploaded" is printed, no host process remains.
- **Negative check:** temporarily change the version in the props file to `9.9.9`; the script must stop at the missing changelog section before any test. Restore `2.0.0`.

### [ ] Step 4: Documentation

- **`Workflow.md`:** new section `## Releases` after "Commits": add user-visible changes to `Unveröffentlicht` in the same commit as the change (internal changes get no entry); for a release, choose the version (major: users must act; minor: new features; patch: fixes only), rename the section to version and date, add a new empty one, raise `Directory.Build.props`, commit, run the script without `-Upload`, push after the user's request, run it with `-Upload`; the user publishes the draft, then `git fetch --tags`.
- **`AGENTS.md`:** one bullet under "Change guidance" (changelog rule, link to "Releases") and the script call under "useful commands".
- **Hosting `README.md`:** short section on starting the release ZIP: start from its folder, `--urls` for the intranet, data location, link to `TrustedHosts`.
- **Run:** `git diff --check`
- **Expected:** no output.

## Review and release (main session)

1. Review the complete diff, run the script without `-Upload` again, and read `notes.md` for correct umlauts.
2. Start the published `app` with a temporary `--DatabaseDirectory` and open it in a browser: the client is trimmed, so `/health` and `/` alone do not prove that it runs. The main pages must load without console errors.
3. Move the plan to `plans/done/` and commit with the changes: `Add changelog, central version and release script`, with a body and a trailer naming the implementing model.
4. Push `master` to `origin`. This makes the 4 existing unpushed commits and the new ones public; approving this plan authorizes this push.
5. Run `scripts\New-Release.ps1 -Upload`.
6. Verify with `gh release view v2.0.0 --json isDraft,targetCommitish,assets,body`: draft, correct commit, ZIP uploaded with the local size and SHA-256.

## Verification

| Criterion | Check |
| --- | --- |
| 1 | Review of step 2, `notes.md` |
| 2 | File versions in step 1, `ProductVersion` check in the script |
| 3 | Script run without `-Upload` |
| 4 | Negative check in step 3; `-Upload` before the commit must stop at the dirty tree (main session, during review); remaining guards by code review |
| 5 | Code review: the only start of the host passes `--DatabaseDirectory` |
| 6 | `gh release view` |

**Manual checks for the user:** extract the ZIP from the draft on the target machine, back up the real databases, start it with `--urls=http://0.0.0.0:5000`, open it from another machine by host name and check foils, orders and options. Then publish the draft on GitHub.
