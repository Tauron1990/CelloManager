# Release automatically after a merged pull request

- **Status:** ready
- **Recommended implementer:** Sonnet. The workflow file is fully specified below and the release logic already exists.

## Context

`scripts/New-Release.ps1` builds a release and uploads it as a GitHub draft, but someone has to start it on their own machine. The user wants larger releases to happen automatically. A larger release is recognized by a branch merged through a pull request. It must also be possible to start a release by hand.

**User decisions**

- Every pull request merged into `master` counts as a larger release; there is no naming scheme.
- Version and changelog section are prepared in the pull request. If the version was not raised, the run fails with a clear message and creates no release. This includes pull requests from bots.
- The release stays a draft; the user publishes it.
- Claude writes the description of the pull request.

## Goal and acceptance criteria

1. Merging a pull request into `master` starts the release and creates a draft from the current `master`.
2. Closing a pull request without merging, and direct pushes to `master`, start no release. Local merges of `task/*` branches therefore do not either.
3. The release can be started by hand on GitHub or with `gh workflow run`, optionally as a trial run without upload.
4. If the version already has a tag or release, including a draft, the run fails before the build.
5. `Workflow.md` describes how the agent prepares the pull request and writes its description.

## Scope

- **Create:** `.github/workflows/release.yml`
- **Modify:** `Workflow.md`, section "Releases"
- **Unchanged:** `scripts/New-Release.ps1` (reused as it is, also locally), the Qodana workflow, the application.
- **Out of scope:** raising versions automatically, a check before the merge, publishing without the user, generating descriptions on GitHub (needs an API key as a secret; Claude writes them in the session instead).

## Facts

- `Assert-UploadAllowed` in the script requires the branch `master` and `HEAD` equal to `origin/master`. The workflow must check out `master`, not the merge ref of the event.
- The repository allows all actions; `gh` is preinstalled on GitHub runners and needs `GH_TOKEN`. Seeing and creating drafts needs `contents: write`.
- A pull request from a fork only gets a read-only token. Such a merge starts no automatic release; use the manual start.
- `workflow_dispatch` only works once the file is on `master`.
- The tests have never run on a GitHub Windows runner; Qodana only builds. The trial run below checks this.
- The draft `v2.0.0` exists, so an upload run must currently stop at "already exists".

## Rules for this task

- Code, comments and commit messages in English.
- The implementer does not commit, push, move the plan, start a workflow or run the script with `-Upload`.
- Follow the stop rules below.

**Acceptance tests:** none; CI configuration and documentation. The runs under "Review and release check" replace them. No task branch.

**Preflight:** branch `master`, `git status --short` prints nothing.

## Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Steps

### [x] Step 1: Release workflow

- **File:** `.github/workflows/release.yml` (create)
- **Critical code** (complete file):
  ```yaml
  name: Release
  on:
    pull_request:
      types: [closed]
      branches:
        - master
    workflow_dispatch:
      inputs:
        upload:
          description: 'Entwurf auf GitHub anlegen (aus = nur bauen und testen)'
          type: boolean
          default: true

  permissions:
    contents: write

  concurrency:
    group: release
    cancel-in-progress: false

  jobs:
    release:
      # A fork only gets a read-only token, so its pull requests need the manual start.
      if: >-
        github.event_name == 'workflow_dispatch' ||
        (github.event.pull_request.merged == true &&
        github.event.pull_request.head.repo.full_name == github.repository)
      runs-on: windows-latest
      timeout-minutes: 30
      steps:
        # The release script only accepts an up-to-date master, not the merge ref of the event.
        - uses: actions/checkout@v7
          with:
            ref: master
            fetch-depth: 0
        - name: 'Setup .NET SDK'
          uses: actions/setup-dotnet@v6
          with:
            global-json-file: global.json
        - name: 'Build and test without upload'
          if: github.event_name == 'workflow_dispatch' && !inputs.upload
          shell: powershell
          run: .\scripts\New-Release.ps1
        - name: 'Build, test and create the draft'
          if: github.event_name != 'workflow_dispatch' || inputs.upload
          shell: powershell
          env:
            GH_TOKEN: ${{ github.token }}
          run: .\scripts\New-Release.ps1 -Upload
  ```
- **Do not:** use `pull_request_target`, or insert the title, branch name or description of a pull request into a `run` line; that would allow script injection.
- **Check:** the file parses as YAML and equals the block above.

### [x] Step 2: Documentation

- **File:** `Workflow.md`, section "Releases"; replace the numbered list after "For a release:", keep the paragraph before it.
- **Change:** describe in this order:
  1. *Larger release:* every pull request merged into `master` starts `.github/workflows/release.yml`. Local merges of task branches and direct pushes do not.
  2. *Preparation on the branch*, by the agent at the user's request: choose the version (keep the existing major/minor/patch rule), rename `Unveröffentlicht` to version and date with a new empty section above it, raise `Version` in `Directory.Build.props`, commit, and run `scripts\New-Release.ps1` without `-Upload`.
  3. *Pull request:* after the user's request, the agent pushes the branch and opens the pull request with `gh pr create`. It writes title and description itself, in German, from the diff against `master` and the changelog: a short summary, the visible changes, what users must do, the checks that were run and the open manual checks. No secrets or personal data. For an existing pull request it uses `gh pr edit`. The user merges.
  4. *Result:* a draft with the changelog section as text. The user checks and publishes it; then `git fetch --tags`.
  5. *Failure:* if the version was not raised, the run stops with "already exists". Correct version and changelog on `master` and start the release by hand.
  6. *By hand:* GitHub, Actions, "Release", "Run workflow", or `gh workflow run release.yml`; add `-f upload=false` for a trial run. `scripts\New-Release.ps1 -Upload` still works locally.
- **Run:** `git diff --check`
- **Expected:** no problems reported.

## Review and release check (main session)

1. Copy the plan to `plans/open/2026-12-30-release-after-merged-pull-request.md`, set it to `ready`, commit it and start the implementing subagent (`sonnet`).
2. Review the diff, move the plan to `plans/done/`, commit as `Create releases after merged pull requests` and push `master`. Approving this plan authorizes this push and the two runs below.
3. Trial run: `gh workflow run release.yml -f upload=false`. Expected: success, all four test projects with exit code 0, "Smoke test passed.", "Nothing was uploaded.".
4. Guard run: first confirm that `v2.0.0` still exists as a draft or release, then `gh workflow run release.yml`. Expected: failure with "already exists" before the build. This also proves that login, clean tree and `origin/master` checks work on the runner.
5. Confirm that the draft `v2.0.0` and its ZIP are unchanged.

If tests fail only on the runner, find the cause first and report it; do not skip tests.

## Verification

| Criterion | Check |
| --- | --- |
| 1 | Review of the condition; fully proven only by the first real pull request |
| 2 | Review of the triggers; the push in step 2 must start no "Release" run |
| 3 | Trial run and guard run |
| 4 | Guard run |
| 5 | Review of `Workflow.md` |
