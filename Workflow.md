# Development workflow

How a change gets from the first idea to the merged task branch, and which skills and plugins help at each point. [Plan.md](Plan.md) is the template for writing and structuring a plan; `AGENTS.md` holds the rules for architecture, UI, deployment and data safety.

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
- **With a specification:** if phase 1 produced or extended a specification, phase 1 ends its session, and that session starts a new one at phase 2; see "Separate brainstorming session". There a planning subagent carries out phases 2 to 4; see "Plan with a subagent".
- **As the planning subagent:** follow only phases 2 to 4, `Plan.md` and the specification.
- **As the subagent that implements a plan:** follow only phase 5 and the plan.

## What the user does

The user states the request, answers questions that only the user can decide, approves a specification in the conversation, decides when a new version is released, and merges its pull request. The agent does everything else without waiting for a go-ahead, including commits, merging the task branch, pushing `develop` and cleaning up. This section is the user's standing request for these steps.

- Do not ask for approval of a plan, a commit, a merge of a task branch or a push. If the user asks to see something first, wait for the answer.
- Never merge a release pull request or enable auto-merge. That merge is the user's approval of the release.
- Stop and ask only if a decision about behavior belongs to the user, if real user data could be affected, or if a check keeps failing and the cause is not in the change.

## Using skills and subagents

- Order of precedence: the user, then `AGENTS.md`, this file and `Plan.md`, then skills. Skills supply the method; storage locations, approvals, tests and commits follow the project rules. The phases name the known deviations.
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
- `release/<version>` prepares a new version; see "Releases".

### Task branch

Every change, including documentation, is made on a local branch `task/<topic>` and merged into `develop` without a pull request; see phase 8.

1. First clean up after a merged release pull request; see "Releases".
2. Create the branch before the first commit of the change, at the latest before the first edit in phase 5: `git fetch origin`, then `git switch --no-track -c task/<topic> origin/develop`. The base branch is `develop` unless the user names another one.
3. If the task branch of the same change already exists, continue on it.
4. If the folder holds another unfinished change, leave it alone and work in a separate Git worktree. Remove that worktree during the cleanup.

**Done when** the path is clear and, for a bug, the cause is known.

## Phase 1: Brainstorm and specify

**Goal:** understand what the user wants and why, and record it if the feature needs a specification. Skip this phase if the request leaves nothing open and needs no specification.

**Skills**

- `superpowers:brainstorming`: for questions, approaches and approval. Deviations:
  - Write the result to `docs/features/` as described below, not to `docs/superpowers/specs`. Record the approaches under "Entscheidungen".
  - If no specification is needed, the user's agreement in the conversation is enough; do not write a design document.
  - A subagent for the builder check is optional.
  - Do not continue with `superpowers:writing-plans`. With a specification, stop as described under "Separate brainstorming session"; otherwise continue with phase 2 or, without a plan, with phase 5.
- `frontend-design:frontend-design`: only when the appearance of a new UI is open. The result must be feasible with Flare components.

### Separate brainstorming session

Brainstorming that leads to a specification gets a session of its own, so that its conversation does not fill the context of the session that coordinates planning, implementation and review. Do not use a subagent for it: a subagent cannot talk to the user, and every question would pass through the main session. Without a specification, stay in the same session, because the result exists only in the conversation.

1. The brainstorming session carries out only phases 0 and 1. It does not start the planning subagent, even after the approval.
2. The specification is the only handover. Before the session ends, everything a later session needs is in it: decisions and rejected alternatives under "Entscheidungen", undecided points under "Offene Fragen".
3. When the specification is approved and committed on the task branch, start the next session yourself, if a tool for starting sessions is available. Its assignment is one sentence with the branch, for example: "Setze `docs/features/<name>.md` auf dem Branch `task/<topic>` um." For an extension, name the requirements as well. It works in the same folder and starts fresh, without this conversation; from then on the brainstorming session changes no files. Without such a tool, continue in the same session at phase 2.
4. If the user pauses before the approval, leave the specification at `draft` and uncommitted, and tell the user its path.
5. Each later revision starts in a new session that reads the existing specification first.
6. The new session starts at phase 2 when it is asked to implement an approved specification. If the specification or an affected requirement is still a `draft`, it says so and does not plan.

The user can ask to continue in the same session instead.

### Feature specifications

A feature specification describes what a feature does and why; the plan describes how one change is carried out. Specifications stay valid after the implementation and are kept up to date, while completed plans are only history.

- Write one for a new feature or a substantial extension with its own behavior or business rules. Bug fixes, refactorings and small additions need only a plan, or neither. An explicit request from the user takes precedence.
- Copy [docs/features/_template.md](docs/features/_template.md) to `docs/features/<short-kebab-case-feature>.md`, without a date in the name, and keep one file per feature. Write it in German, because it is the interface between the user and the agents; keep the file name, status values, marks, requirement numbers and code identifiers as in the template.
- Create the draft while brainstorming a feature with the user, as soon as it is clear that the feature needs a specification, and keep it up to date during the conversation. Record the results, not the course of the conversation; do not write a separate brainstorming document.
- Record seriously considered but rejected alternatives with the reason under "Entscheidungen". Do not propose a rejected alternative again unless the reason no longer applies.
- Start with `Status: draft`. Only the user's approval changes it to `approved`, and only when no open questions remain. Commit the approved specification before the plan. The reviewer sets it to `implemented` as described under "Final review".
- When extending an `implemented` feature, keep its status and mark each new or changed requirement with `(draft)` or `(approved)` after its number; the same approval rule applies. For a changed requirement, keep the current text until the change is built. The reviewer removes the marks on completion.
- Do not write a `ready` plan for a feature or requirement that is still a `draft`.
- The plan names the specification and the requirements it covers, and copies those requirements, translated into English without changing their meaning, into its acceptance criteria so that the implementer needs only the plan. The specification does not link to plans, because their path changes on completion.
- If planning or implementation shows that the specification is wrong or incomplete, ask the user and correct the specification first, then the plan.

**Done when** the user has approved the specification, it is committed and the implementation has been started, or the user has agreed to the approach if no specification is needed.

## Phase 2: Investigate and design

**Goal:** make every design decision, so that none is left to the implementer.

**Skills and references**

- `rider-skills:navigating-code` together with [.agents/skills/jetbrains-rider/SKILL.md](.agents/skills/jetbrains-rider/SKILL.md): find symbols, callers and implementations. Use text search if Rider is not available.
- [docs/service-specification.md](docs/service-specification.md): for every new or changed service.
- `flare-blazor`: for every change to the UI; do not write the Flare API from memory.
- Context7: for the API, options or version of any other library you are not sure about.
- `entity-framework-core` and `optimizing-ef-core-queries` in `Src/CelloManager.Data/.agents/skills`: for entities, migrations and queries. Read their `SKILL.md` directly.
- `smooth-ux:smooth-ux` and `frontend-ui-engineering:frontend-ui-engineering`: written for React. Use only their principles for feedback and accessibility. Do not adopt optimistic list updates: changed state reaches the view models only through the event stream.

### Plan with a subagent

If phase 1 produced or extended a specification, one subagent carries out phases 2 to 4 and is the planner in the sense of this file and `Plan.md`. Otherwise the main session is the planner.

1. The main session checks that the specification or the affected requirements are `approved` and committed.
2. It starts one new subagent (Agent tool, type `general-purpose`, not a fork) without setting `model`, so that it uses the model of the main session. The assignment contains:
   - the path of the specification, the requirements to plan and the current branch;
   - the instruction to read `AGENTS.md`, this file, `Plan.md` and the specification first, and to follow phases 2 to 4 with their skills;
   - an implementer named by the user, if there is one;
   - the instruction to commit only the acceptance tests with their stubs and the finished plan, not to push, not to implement the change and not to change the specification;
   - the required report: path and status of the plan, branch and commits, recommended implementer with the reason, result of the checks before handoff, assumptions and open questions.

   It does not contain the course of the conversation. If the subagent would need something from it, the specification is incomplete: complete it with the user's approval first.
3. The main session does not change any files in the meantime.
4. The subagent cannot ask the user. If a decision belongs to the user or the specification is wrong or incomplete, it stops, leaves the plan at `draft` and reports the question. The main session asks the user, corrects and commits the specification if necessary, and continues the same subagent with `SendMessage`. If the question needs a longer discussion, it goes back to a brainstorming session instead.
5. The main session reads the finished plan and the acceptance tests and checks that they cover the specification. It sends problems to the same subagent. Then it tells the user in a few sentences what will be built and by which model, and continues with phase 5 without waiting.

Without a subagent tool, the main session carries out phases 2 to 4 itself.

### Before writing the plan

1. Extract the requested outcome, constraints and acceptance criteria. Separate facts from assumptions; ask a focused question if a decision is essential and cannot be inferred safely.
2. Inspect the relevant files, callers, existing UI patterns and tests. Use actual repository paths and symbols; do not invent APIs, components, routes or commands.
3. Identify affected layers and dependencies, including shared contracts, client proxies, host endpoints and persistence when applicable. Preserve data safety and other rules in `AGENTS.md`.
4. Choose the smallest change that satisfies the request. Record anything deliberately out of scope and any known blocker.
5. Resolve every open question yourself or ask the user. A plan with an unresolved decision is a draft: mark it `Status: draft` and do not hand it over.
6. Choose the recommended implementer; see "Recommended implementer".

### Recommended implementer

Recommend Sonnet if it can implement the whole plan reliably, otherwise Opus. Do not recommend a model weaker than Sonnet, even for mechanical changes. The most demanding step decides; do not assign models to individual steps.

| Model | Suitable for |
| --- | --- |
| Sonnet | Mechanical changes, changes across several files, new view models and components, or API changes along existing patterns. The design is decided and acceptance tests cover the behavior. |
| Opus | Concurrency, EF migrations, service lifetimes, data safety, security, bugs with an unknown cause, open-ended UI design, or behavior that tests cover only partly. |

- When in doubt, recommend Opus.
- An Opus topic may go to Sonnet only if the plan contains the critical code and the planner has compiled and tested it.
- Give the reason in one sentence that names the deciding step or risk. If Sonnet would become suitable through a small change to the plan, make that change instead of only mentioning it.
- The main session uses the recommended model unless the user names another one. If the user chooses a weaker model than recommended, add the missing detail before handing over the plan.

**Done when** no decision is open and the implementer is chosen.

## Phase 3: Write acceptance tests

**Goal:** define the required behavior as failing tests before the implementation.

**Skills**

- `rider-skills:finding-tests`: find existing tests of the affected C# members before writing new ones.
- `superpowers:test-driven-development`: for writing tests and checking that they fail for the right reason. Deviation: the planner writes the acceptance tests and the implementer makes them pass. The exceptions below also apply.

### Acceptance tests

For every change in behavior, the planner writes the acceptance tests before handing over the plan. The implementer makes them pass and never edits them. Documentation, purely visual changes and refactorings without a change in behavior need none; state the reason in the plan and name the existing tests that must stay green.

1. Make sure that the task branch from phase 0 is checked out and record its name and the base branch in the plan.
2. Write the tests in the existing test projects, in files of their own. Cover every automatable acceptance criterion, including failure and boundary cases, so that code written only to satisfy one example does not pass. Test observable behavior, not implementation details the plan does not prescribe.
3. If the tests need types or members that do not exist yet, add stubs with the final signatures whose bodies throw `NotImplementedException`. Update all implementers of a changed interface so that the affected projects compile. Do not add any other production code.
4. Run the tests. Each must fail at the expected assertion or stub, not because of its setup. Mark a test that already passes as a regression guard in the plan. All tests that existed before must give their baseline result.
5. Commit only the tests and stubs locally and record the full commit hash and the protected test files in the plan. Do not push this commit before the implementation is complete.

If a test turns out to be wrong, only the planner or reviewer corrects it, in a new commit, and updates the hash in the plan.

The change counts as implemented when all acceptance tests pass unchanged, the existing tests still give their baseline result, and the diff review succeeds. Passing tests alone are not enough. UI checks are separate; see phase 7.

**Done when** the tests and stubs are committed on the task branch and fail for the expected reason, or the reason for having none is known.

## Phase 4: Write the plan

**Goal:** a plan that the implementer can carry out without this conversation. Write and structure it according to [Plan.md](Plan.md).

**Skills**

- `superpowers:writing-plans`: use its self-review in addition to the checks below. Deviations: the format comes from `Plan.md` and the location from "Where plans are stored"; there are no commit steps and no question about the execution method.

### Where plans are stored

Save every implementation plan as a Markdown file in the repository-root folder `plans`:

- `plans/open/` holds plans that are waiting for implementation or in progress.
- `plans/done/` holds plans whose changes are implemented and verified; the move is part of the implementation commit.

Name the file `YYYY-MM-DD-<short-kebab-case-topic>.md`, using the creation date and an English topic, for example `plans/open/2026-12-29-prevent-duplicate-orders.md`. Use one file per task and update it when the plan changes instead of adding a copy. Move it to `plans/done/` with its name unchanged once the work is complete. Create missing folders as needed.

Plans are tracked in Git. The planner commits a `ready` plan in a commit of its own on the task branch, after the acceptance tests, because the plan records their commit hash. The commit that completes the work also contains the plan with its ticked steps and its move to `plans/done/`. Do not put secrets or personal data into a plan. If a tool requires its own plan location, copy the final plan to `plans/open/`.

The tracked files in `.junie/plans` predate this rule; leave them in place and do not add new plans there.

### Check before handoff

The planner checks the finished plan before setting it to `ready`. A full trial implementation is not required.

1. Confirm by search that every path and symbol exists and that every anchor text, where used, occurs exactly once. For symbols and anchors created or changed by an earlier step, check them against that step's description.
2. Walk through the step order: no step may depend on something that a later step introduces, and the affected projects must compile after each step unless the plan states an exception.
3. Run the check commands against the unchanged code where they already apply, and confirm the baseline results stated in the plan.
4. Confirm that the acceptance tests and stubs are committed (the plan follows in its own commit once it is `ready`), that the affected projects compile and that each test fails for the expected reason.
5. Only if the plan contains critical code, such as locking, transactions or migrations: compile that part and run its acceptance tests against it in a separate temporary Git worktree, then remove the worktree.
6. Confirm that every acceptance criterion maps to an acceptance test, another automated check or a UI check for phase 7 and that no step requires a decision or further investigation.
7. Confirm that the recommended implementer still fits the finished steps and that its reason is stated.

If a required check is not possible, for example in plan mode, keep the plan at `draft`, state what is unchecked and complete the check before handing it over.

**Done when** the plan is `ready` and committed, and the main session has checked it.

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
   - the path of the plan, the branch and the instruction to read `AGENTS.md` and the plan first;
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
- Exception for planners, including the planning subagent: commit acceptance tests that still fail, together with their stubs, only on the local task branch described under "Acceptance tests". Say in the commit message that the implementation is pending. Commit the finished plan separately as described under "Where plans are stored".
- The commit message must describe the changes and note which AI made them, including the model, for example as a trailer: `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.
- Never commit directly on `develop` or `master`. `develop` changes only through merged task branches and merges of `master`, `master` only through pull requests. Never push with force.

## Releases

[CHANGELOG.md](CHANGELOG.md) is written in German for end users. Add every user-visible change to its `Unveröffentlicht` section in the same commit as the change; internal changes get no entry.

A pull request is only for a new version, and only the user merges it. Prepare one when the user asks for a release, not after every change. In Claude Code the user can type `/release [version]` for this; the same command cleans up after the merge (`.claude/commands/release.md`).

The steps:

1. *Preparation* on a branch `release/<version>` from the current `origin/develop`: if `origin/master` has commits that `origin/develop` lacks, merge it into the release branch first. Then choose the version (major if users must act, minor for new features, patch for fixes only), rename `Unveröffentlicht` to `[<version>] - <yyyy-MM-dd>` and add a new empty `Unveröffentlicht` section above it, raise `Version` in `Directory.Build.props`, commit both files, and run `scripts\New-Release.ps1` without `-Upload`, which tests, builds the ZIPs for Windows and Linux and checks both. The one for Linux is checked in WSL, which needs a distribution with `curl` and with `python3` or `unzip`.
2. *Pull request:* push the branch and open the pull request against `master` with `gh pr create`. Write title and description in German from the changelog: a short summary, the visible changes, what users must do, the version that the merge publishes, the checks that were run and what could not be checked. No secrets or personal data. Fix failing checks that the release causes. Then give the user the link and the version. Never merge it yourself.
3. *Release:* the merged pull request starts `.github/workflows/release.yml`. If the tag of the version already exists, the run ends without a release. Otherwise three jobs follow one another: `build` tests again on Windows, builds both ZIPs and checks the one for Windows; `linux` runs the Core tests on Linux and checks the other ZIP; `publish` publishes the release on GitHub with both ZIPs and the changelog section as text. It runs only if both checks have passed. Installations then offer the version to their users, so everything must be checked before the merge. A direct push to `master` does not start this workflow.
4. *After the merge:* confirm with `gh pr view <number> --json state,headRefOid` that the state is `MERGED` and that the local branch has no commit after `headRefOid`; otherwise keep the branch and tell the user. Run `git switch master`, `git pull --ff-only` and `git fetch --prune --tags`, then bring the release back into `develop`: `git switch develop`, `git pull --ff-only`, `git merge origin/master` and `git push origin develop`. Delete the release branch as in phase 8 and check that the release is published. Merge `master` into `develop` in the same way after any other pull request that was merged into `master`.
5. *Release text:* the marker `<!-- Startskript: N -->` at the end must stay when the text is edited, because the automatic update on Windows reads it. In the same way, `(Startskript N)` must stay in the label of the Linux ZIP, because the update on Linux reads it.
6. *Failure:* nothing is published. Find the cause in the log. If the repository needs a correction, make it on a new branch `release/<version>` from `origin/master` and open another pull request against `master`; its merge starts the run again. Otherwise start the run again by hand.
7. *By hand:* GitHub, Actions, "Release", "Run workflow", or `gh workflow run release.yml`; add `-f upload=false` for a trial run. `scripts\New-Release.ps1 -Upload` still works locally and also needs WSL.
