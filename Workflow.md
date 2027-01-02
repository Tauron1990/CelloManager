# Development workflow

How a change gets from the first idea to the merged task branch, and which skills and plugins help at each point. [Plan.md](Plan.md) is the template for writing and structuring a plan; `AGENTS.md` holds the rules for architecture, UI, deployment and data safety.

Three parts are in files of their own, because most tasks do not need them. Read each one completely when its phase begins:

- [docs/workflow/specification.md](docs/workflow/specification.md): phase 1, brainstorming and feature specifications.
- [docs/workflow/planning.md](docs/workflow/planning.md): phases 2 to 4, design, acceptance tests and plan.
- [docs/workflow/releases.md](docs/workflow/releases.md): new versions.

## Overview

| Phase | Who | Result | Skills and tools |
| --- | --- | --- | --- |
| 0 Classify | Main session | Chosen path | `superpowers:systematic-debugging`, `rider-skills:debugging-code` |
| 1 Brainstorm and specify | Main session with the user; a session of its own if a specification is needed | Approved specification, if one is needed | `superpowers:brainstorming`, `frontend-design:frontend-design` |
| 2 Investigate and design | Planning subagent with a specification, otherwise main session | Decided design, recommended implementer | `rider-skills:navigating-code`, `flare-blazor`, Context7, EF Core skills |
| 3 Write acceptance tests | Same as phase 2 | Failing tests on the task branch | `superpowers:test-driven-development`, `rider-skills:finding-tests` |
| 4 Write the plan | Same as phase 2; the main session checks the plan | Committed plan with status `ready` | `superpowers:writing-plans` |
| 5 Implement | A new subagent | Uncommitted changes and a report | `superpowers:test-driven-development`, `flare-blazor`, `rider-skills:refactoring-code`, `superpowers:systematic-debugging`, `superpowers:verification-before-completion` |
| 6 Review and complete | Main session | Commit on the task branch | `code-review`, `security-review`, `superpowers:receiving-code-review`, `superpowers:verification-before-completion` |
| 7 Check the UI | Main session | Checked UI, list of what could not be checked | Browser tools, Playwright, `rider-skills:dottrace-capture` |
| 8 Deliver | Main session | Change on `develop`, no task branch | Git; for a release `gh` and `scripts\New-Release.ps1` |

- **With a plan:** go through all phases in order. Skip the specification or the acceptance tests only where their sections allow it.
- **Without a plan:** go from phase 0 to 5, then through 6 to 8. The main session implements the change itself and may use subagents.
- **With a specification:** if phase 1 produced or extended a specification, phase 1 ends its session, and that session starts a new one at phase 2; see "Separate brainstorming session" in [specification.md](docs/workflow/specification.md). There a planning subagent carries out phases 2 to 4; see "Plan with a subagent" in [planning.md](docs/workflow/planning.md).
- **As the planning subagent:** follow only phases 2 to 4, `Plan.md` and the specification, with the sections "Using skills and subagents" and "Commits" below.
- **As the subagent that implements a plan:** follow only phase 5 and the plan.

## What the user does

The user states the request, answers questions that only the user can decide, approves a specification in the conversation, decides when a new version is released, and merges its pull request. The agent does everything else without waiting for a go-ahead, including commits, merging the task branch, pushing `develop` and cleaning up. This section is the user's standing request for these steps.

- Do not ask for approval of a plan, a commit, a merge of a task branch or a push. If the user asks to see something first, wait for the answer.
- Never merge a release pull request or enable auto-merge. That merge is the user's approval of the release.
- Stop and ask only if a decision about behavior belongs to the user, if real user data could be affected, or if a check keeps failing and the cause is not in the change.

## Using skills and subagents

- Order of precedence: the user, then `AGENTS.md`, this file with its parts in `docs/workflow/` and `Plan.md`, then skills. Skills supply the method; storage locations, approvals, tests and commits follow the project rules. The phases name the known deviations.
- Load a skill when its phase or step begins, and only if it fits the task.
- If a skill, plugin or tool is unavailable, for example in another agent, follow the phase without it.
- This workflow is the user's standing request to use subagents: every model, including a planning or implementing subagent, may start them in any phase whenever it considers them appropriate, without asking. The planning subagent and the implementing subagent described below are the default for changes with a specification or a plan.
  - Subagents are worth it for broad searches, independent questions that can be answered in parallel, extensive output that would fill the context, and a review with fresh eyes. Do small tasks directly, because every subagent has to read the context again.
  - Give each one a complete assignment: goal, files or area, limits and the required report. It does not know the conversation.
  - Only one agent at a time changes files or builds in a working directory. Subagents that run in parallel only read.
  - Additional subagents do not commit, push, merge or ask the user. Whoever starts one checks its result before relying on it.
- `superpowers:executing-plans` and `superpowers:subagent-driven-development` are not used: the first implements in the current session, the second starts an implementer and a reviewer for every task and commits each one. Phase 5 replaces both.
- `superpowers:using-git-worktrees`, `superpowers:finishing-a-development-branch` and `feature-dev:feature-dev` are not part of this workflow. Use them only when the user asks.

## Phase 0: Classify

**Goal:** decide whether the change needs a plan. Loose ideas that nobody is working on yet belong in [docs/ideas.md](docs/ideas.md).

**Skills**

- `superpowers:systematic-debugging`: for every bug whose cause is unknown, before proposing a fix.
- `rider-skills:debugging-code`: when only runtime values explain the behavior. Observe the traps in [.agents/skills/jetbrains-rider/SKILL.md](.agents/skills/jetbrains-rider/SKILL.md); starting the host can open production data.

### When a plan is needed

Risk decides, not size. An explicit request from the user for or against a plan takes precedence.

Implement directly, without a plan file, when the change can be described unambiguously in one or two sentences and a mistake is easy to notice and revert:

- text, spacing, colors and documentation;
- bugs with a known cause in one or two places; add a test that reproduces the bug first when practical;
- small additions that follow an existing pattern in the repository.

Write a plan when at least one of these applies, even if the diff is small:

- the change spans several layers, such as shared contract, client proxy, endpoint and repository;
- it affects the database, EF migrations, concurrency, service lifetimes, data safety or security;
- design decisions are open or the user wants to approve the solution first;
- Sonnet is to implement a change that is not trivial.

In between, describe the intended change to the user in a few sentences and start without waiting for an answer. If the cause of a bug is unknown, investigate it first and then decide.

### Branches

- `develop` collects the changes for the next version. Task branches start from it and are merged back into it.
- `master` holds the released versions and changes only through pull requests that the user merges.
- `release/<version>` prepares a new version; see [releases.md](docs/workflow/releases.md).

### Task branch

Every change, including documentation, is made on a local branch `task/<topic>` and merged into `develop` without a pull request; see phase 8.

1. First clean up after a merged release pull request; see "After the merge" in [releases.md](docs/workflow/releases.md).
2. Create the branch before the first commit of the change, at the latest before the first edit in phase 5: `git fetch origin`, then `git switch --no-track -c task/<topic> origin/develop`. The base branch is `develop` unless the user names another one.
3. If the task branch of the same change already exists, continue on it.
4. If the folder holds another unfinished change, leave it alone and work in a separate Git worktree. Remove that worktree during the cleanup.

**Done when** the path is clear and, for a bug, the cause is known.

## Phase 1: Brainstorm and specify

**Goal:** understand what the user wants and why, and record it if the feature needs a specification. Skip this phase if the request leaves nothing open and needs no specification.

Read [docs/workflow/specification.md](docs/workflow/specification.md) before you start this phase. It describes when a feature needs a specification, how the user approves it and why this phase gets a session of its own.

## Phases 2 to 4: Design, acceptance tests, plan

With an approved specification, the main session starts a planning subagent for these phases. Otherwise it carries them out itself if the change needs a plan; without a plan, it goes on with phase 5.

Read [docs/workflow/planning.md](docs/workflow/planning.md) before starting the planning subagent, writing acceptance tests or writing a plan. It also describes how to choose the implementer, where plans are stored and how the main session checks a finished plan.

## Phase 5: Implement

**Goal:** all steps of the plan are carried out and their checks pass.

**Skills**, loaded by whoever implements

- `superpowers:test-driven-development`: for every additional test and, without a plan, for behavior changes and bug fixes. Never edit the acceptance tests of a plan.
- `flare-blazor`: before changing `.razor` files or view models.
- `rider-skills:refactoring-code`: for renaming, moving or deleting symbols and for changing signatures, if Rider is available.
- `superpowers:systematic-debugging`: when a check fails. The stop rules of the plan limit the number of corrections.
- `superpowers:verification-before-completion`: before reporting success.

### Implement a plan with a subagent

1. The main session checks that the plan is `ready` and committed and that the task branch is checked out.
2. It starts one new subagent (Agent tool, type `general-purpose`, not a fork, never the planning subagent) and sets `model` to the implementer named in the plan (`sonnet` or `opus`). The assignment contains:
   - the path of the plan, the branch and the instruction to read the plan first; `AGENTS.md` only if the agent does not load it by itself, as subagents of Claude Code do through `CLAUDE.md`;
   - the skills from the list above that the plan needs;
   - the instruction to follow the stop rules in the plan, and not to commit, push, merge or move the plan;
   - the required report: changed files, result of every check, deviations and open points.

   It does not contain the course of the conversation. If the subagent would need something from it, the plan is incomplete: add it to the plan.
3. The subagent works through the steps in order in the normal working directory and ticks each one in the plan once its check passes. The main session does not change any files in the meantime.
4. The subagent leaves its changes uncommitted, whatever its model, and reports.
5. If it stops early, the main session finds the cause, corrects the plan if necessary and continues the same subagent with `SendMessage`. Decisions about behavior or design go to the user.
6. If the review in phase 6 finds extensive problems, send them to the same subagent. The main session fixes small ones itself.

Without a subagent tool, the recommended model implements the plan in a new session under the same rules and hands it over for review.

**Done when** all steps are ticked and the report is available or, without a plan, the change is complete and its checks pass.

## Phase 6: Review and complete

**Goal:** a verified commit on the task branch. The main session does not rely on the subagent's report; it inspects the diff and runs the tests itself.

**Skills**

- `code-review` (built in): review the uncommitted diff in step 3 below. The plugin skill `code-review:code-review` is only for pull requests.
- `security-review`: additionally when endpoints, file import, path handling or `CrossSiteProtectionMiddleware` change.
- `superpowers:receiving-code-review`: check each finding before acting on it.
- `superpowers:verification-before-completion`: before the commit and the final report.

### Final review

Whoever reviews and commits a completed change (the user, a stronger model, or the implementing model itself if it commits directly) works through these steps in order. Models that hand over their changes under "Commits" skip this section.

1. Check the Windows integrity level of the repository folder. Sandboxed tools can leave it at `Low`; programs started from `bin` then run with restricted rights, `dotnet test` aborts with `Win32Exception (5)` and tests cannot write to `%TEMP%`. Run from the repository root in PowerShell:

   ```powershell
   icacls . | Select-String 'Low Mandatory Level|Niedrige Verbindlichkeitsstufe'
   ```

   No output means that nothing needs to be done. Otherwise reset the level to medium, run the check again and mention the reset in the report:

   ```powershell
   icacls . /setintegritylevel '(OI)(CI)M'
   ```

   Change only the repository folder. If the reset fails or the level is still low, stop and report it.
2. If the plan has acceptance tests, check that they are unchanged since the commit recorded in the plan. The command must print nothing; otherwise stop and report the difference:

   ```powershell
   git diff <acceptance-test-commit> -- <protected test files>
   ```

3. Inspect the complete diff against the task or plan. Check that no `NotImplementedException` stub from the plan remains, that the code does not merely special-case the test data, and that any other new tests fail without the fix.
4. Run the acceptance tests and the other relevant tests in the repository. Fix problems before continuing and mention them in the report.
5. If the change completes a feature specified in `docs/features/`, check that the specification matches the result and set its status to `implemented`, or remove the marks from the completed requirements of an extension; keep `approved` while requirements are still missing. Include it in the commit.
6. Move a completed plan to `plans/done/` and commit it together with the changes according to "Commits". The merge follows in phase 8. Stage only explicit paths, including the old and new path of the plan. If a copy of the plan exists outside `plans/`, for example in the repository root, check that it contains nothing that is missing from the moved plan, then delete it and remove it from the Git index. Never commit that copy.
7. Continue with phase 7 if the change affects the UI, otherwise with phase 8.

**Done when** the change is committed on the task branch.

## Phase 7: Check the UI

**Goal:** the agent checks the parts that tests cannot cover. Skip this phase if the change does not affect the UI.

**Skills and tools**

- The browser tools of the agent or Playwright.
- `rider-skills:dottrace-capture`: when the user reports slow behavior.

1. Start the host only with `--DatabaseDirectory=C:\Temp\cello`; see "Data safety" in `AGENTS.md`.
2. Work through the UI checks of the plan or, without a plan, through the changed pages: navigation, interactions, relevant states, keyboard use and a narrow and a wide window.
3. If a feature depends on the browser context, check it through a non-`localhost` HTTP address. A successful test on `localhost` does not prove that it works in the intranet; see "Deployment constraints" in `AGENTS.md`.
   Two console errors are harmless: a 404 for `_framework/dotnet-browser-tools/hot-reload-settings.json` occurs only in debug builds, and the built-in browser of the Claude app cannot register the service worker, unlike regular browsers.
4. Stop the host that you started.
5. Fix the problems you find and repeat phase 6 for the correction.
6. Note what could not be checked, for example printing, a second computer or matters of taste. It goes into the final report and does not block the merge.

**Done when** every check has passed or is noted as not checked.

## Phase 8: Deliver

**Goal:** the change is on `develop` on GitHub and the task branch is gone. A task needs no pull request; see "Releases" for new versions.

1. *Version:* do not raise `Version` in `Directory.Build.props`. Visible changes stay under `Unveröffentlicht` in `CHANGELOG.md` until the user asks for a release.
2. *Update:* run `git fetch origin`. If `origin/develop` has new commits, merge it into the task branch, resolve conflicts there and repeat the relevant tests.
3. *Merge:* only when the relevant tests are green and the working tree has no uncommitted changes of the task: `git switch develop`, `git pull --ff-only`, then `git merge --no-ff task/<topic>`.
4. *Push:* `git push origin develop`, never with force. If the push is rejected because `origin/develop` has moved, run `git fetch origin`, merge `origin/develop` into `develop`, repeat the relevant tests and push again.
5. *Clean up:* delete the branch with `git branch -d task/<topic>`, never with `-D`; if Git refuses, keep the branch and report it. If the branch exists on GitHub, delete it with `git push origin --delete task/<topic>`. Delete no other branches, in particular never `develop`.
6. *Report:* tell the user what was merged and what could not be checked. Qodana analyzes `develop` only after the push; if it reports a problem that the change caused, correct it in a new change.

If the user wants to see the change before the merge, wait for the answer.

**Done when** `develop` is pushed and the task branch is deleted locally and on GitHub.

## Commits

- Exception for small models (such as Qwen3.5-9B or other small local models): do not commit. Leave the completed changes uncommitted in the working tree, report the changed files and the check results, and stop. The user or a stronger model reviews the diff and commits it.
- Exception for whoever implements a plan from `plans/`, whatever the model (the subagent from phase 5 or a model in a new session): do not commit, merge or move the plan, even if the plan contains a commit command. Run the plan's checks, leave the changes uncommitted on the task branch, report the changed files and the check results, and stop. The main session, the user or a stronger model does the final review and commits. Without a plan, Sonnet commits like all other models.
- In all other cases, models commit completed and verified changes directly, without waiting for a separate request. Include only files that belong to the task; leave unrelated user changes, including already staged ones, out of the commit.
- Exception for planners, including the planning subagent: commit acceptance tests that still fail, together with their stubs, only on the local task branch described under "Acceptance tests" in [planning.md](docs/workflow/planning.md). Say in the commit message that the implementation is pending. Commit the finished plan separately as described under "Where plans are stored" in the same file.
- The commit message must describe the changes and note which AI made them, including the model, for example as a trailer: `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.
- Never commit directly on `develop` or `master`. `develop` changes only through merged task branches and merges of `master`, `master` only through pull requests. Never push with force.

## Releases

[CHANGELOG.md](CHANGELOG.md) is written in German for end users. Add every user-visible change to its `Unveröffentlicht` section in the same commit as the change; internal changes get no entry.

A pull request is only for a new version, and only the user merges it. Prepare one when the user asks for a release, not after every change. Read [docs/workflow/releases.md](docs/workflow/releases.md) before preparing a release, and when a release pull request was merged and its cleanup is missing.
