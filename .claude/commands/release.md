---
description: Bereitet eine neue Version vor und öffnet den Pull Request, oder räumt nach dessen Merge auf
argument-hint: "[Version, zum Beispiel 3.2.0]"
disable-model-invocation: true
---

# Release

Arguments of the user: `$ARGUMENTS`

The user has asked for a release by typing this command. Read `docs/workflow/releases.md` and the sections "Final review", "Phase 8: Deliver" and "Commits" of `Workflow.md` completely now and follow them; they are the source of truth, and this file only decides where to start. Tell the user about progress and results in German.

## 1. Check

Run `git fetch --prune --tags origin`. Then look at the working tree, the worktrees, all local branches, `gh pr list --base master --state all`, the tags, `Version` in `Directory.Build.props` and the section `Unveröffentlicht` of `CHANGELOG.md` on `origin/develop`.

Stop and tell the user the reason if

- the working tree has changes, or `develop` has commits that are not pushed;
- an argument is given that is not a version of the form `1.2.3`, is not higher than the last released version or already has a tag.

A branch `task/*` with commits that `origin/develop` lacks is unfinished work and will not be part of the release. Name it and ask whether to continue without it.

## 2. Choose the step

Take the first case that applies:

1. **A release pull request is open:** do not create another one. Report its link, version and checks. Fix failing checks that the release causes.
2. **A release pull request is merged, but `origin/develop` lacks commits of `origin/master`, the release branch still exists, or `Version` on `origin/master` has no published release:** carry out what is missing of *After the merge*, then check the publication as described below. Then stop. Do not prepare another version in the same run.
3. **A branch `release/*` exists without a pull request:** an earlier preparation was interrupted. Check what it contains, continue there instead of starting again, and repeat the checks.
4. **`Unveröffentlicht` has no entries:** there is nothing to release. Check the publication of the last version as described below, report both and stop.
5. **Otherwise:** carry out *Preparation* and *Pull request*. Use the version from the argument; without one, choose it by the rules in `docs/workflow/releases.md` and state the reason. If a version from the argument contradicts these rules, for example a patch with new features, ask before continuing.

To check the publication, look at the release with `gh release view v<version> --json isDraft,assets,body` and at the run of `release.yml`. The release is complete if it is not a draft, has both ZIPs, its text ends with `<!-- Startskript: N -->` and the label of the Linux ZIP contains `(Startskript N)`. If the run is still in progress, say so and tell the user to type `/release` again later. If it failed, follow *Failure*.

`scripts\New-Release.ps1` takes longer than a command in the foreground may. Run it in the background without `-Upload` and wait for its end. Some tests are skipped while another CelloManager runs; never stop that process, but name the skipped tests in the pull request.

## 3. Report

After *Pull request*, give the user

- the link and the version, with the reason for it;
- the visible changes in a few words, and what users must do;
- the checks that were run, and everything that is still untested;
- the next steps: the user merges the pull request, which publishes the version, and then types `/release` again to clean up.

## Limits

- Never merge the pull request, enable auto-merge, force a push, move a tag or use `-Upload`.
- Never start the host against the real databases.
- If a check fails, do not open the pull request. Report the failure with its output.
