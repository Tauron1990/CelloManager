# Implementation planning guide

Use this guide when preparing an implementation plan. Write for an implementer who has the repository but not your investigation or assumptions. Omit irrelevant steps and do not expand the scope.

Write plans in English: it matches the code and the repository rules.

Recommend one implementer for the whole plan as described in "Recommended implementer", unless the user names one. Claude Sonnet is the minimum: write every plan so that Sonnet can implement it reliably, and do not add detail that only a smaller model would need. Whichever model it is, the planner does the investigation, design and decisions. The implementer reads the named files, applies existing patterns and writes routine code on its own, but must not have to make design decisions. A smaller task may have fewer steps, but never less clear ones.

## When a plan is needed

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

In between, describe the intended change to the user in a few sentences before starting. If the cause of a bug is unknown, investigate it first and then decide.

## Feature specifications

A feature specification describes what a feature does and why; the plan describes how one change is carried out. Specifications stay valid after the implementation and are kept up to date, while completed plans are only history.

- Write one for a new feature or a substantial extension with its own behavior or business rules. Bug fixes, refactorings and small additions need only a plan, or neither. An explicit request from the user takes precedence.
- Copy [docs/features/_template.md](docs/features/_template.md) to `docs/features/<short-kebab-case-feature>.md`, without a date in the name, and keep one file per feature. Write it in German, because it is the interface between the user and the agents; keep the file name, status values, marks, requirement numbers and code identifiers as in the template.
- Create the draft while brainstorming a feature with the user, as soon as it is clear that the feature needs a specification, and keep it up to date during the conversation. Record the results, not the course of the conversation; do not write a separate brainstorming document.
- Record seriously considered but rejected alternatives with the reason under "Entscheidungen". Do not propose a rejected alternative again unless the reason no longer applies.
- Start with `Status: draft`. Only the user's approval changes it to `approved`, and only when no open questions remain. Commit the approved specification before the plan. The reviewer sets it to `implemented` as described under "Final review" in `AGENTS.md`.
- When extending an `implemented` feature, keep its status and mark each new or changed requirement with `(draft)` or `(approved)` after its number; the same approval rule applies. For a changed requirement, keep the current text until the change is built. The reviewer removes the marks on completion.
- Do not write a `ready` plan for a feature or requirement that is still a `draft`.
- The plan names the specification and the requirements it covers, and copies those requirements, translated into English without changing their meaning, into its acceptance criteria so that the implementer needs only the plan. The specification does not link to plans, because their path changes on completion.
- If planning or implementation shows that the specification is wrong or incomplete, ask the user and correct the specification first, then the plan.

## Before writing the plan

1. Extract the requested outcome, constraints and acceptance criteria. Separate facts from assumptions; ask a focused question if a decision is essential and cannot be inferred safely.
2. Inspect the relevant files, callers, existing UI patterns and tests. Use actual repository paths and symbols; do not invent APIs, components, routes or commands.
3. Identify affected layers and dependencies, including shared contracts, client proxies, host endpoints and persistence when applicable. Preserve data safety and other rules in `AGENTS.md`.
4. Choose the smallest change that satisfies the request. Record anything deliberately out of scope and any known blocker.
5. Resolve every open question yourself or ask the user. A plan with an unresolved decision is a draft: mark it `Status: draft` and do not hand it over.
6. Choose the recommended implementer; see "Recommended implementer".

## Recommended implementer

Recommend Sonnet if it can implement the whole plan reliably, otherwise Opus. Do not recommend a model weaker than Sonnet, even for mechanical changes. The most demanding step decides; do not assign models to individual steps.

| Model | Suitable for |
| --- | --- |
| Sonnet | Mechanical changes, changes across several files, new view models and components, or API changes along existing patterns. The design is decided and acceptance tests cover the behavior. |
| Opus | Concurrency, EF migrations, service lifetimes, data safety, security, bugs with an unknown cause, open-ended UI design, or behavior that tests cover only partly. |

- When in doubt, recommend Opus.
- An Opus topic may go to Sonnet only if the plan contains the critical code and the planner has compiled and tested it.
- Give the reason in one sentence that names the deciding step or risk. If Sonnet would become suitable through a small change to the plan, make that change instead of only mentioning it.
- The recommendation is advice: the user decides. If the user chooses a weaker model than recommended, add the missing detail before handing over the plan.

## Where plans are stored

Save every implementation plan as a Markdown file in the repository-root folder `plans`:

- `plans/open/` holds plans that are waiting for implementation or in progress.
- `plans/done/` holds plans whose changes are implemented and verified; the move is part of the implementation commit.

Name the file `YYYY-MM-DD-<short-kebab-case-topic>.md`, using the creation date and an English topic, for example `plans/open/2026-12-29-prevent-duplicate-orders.md`. Use one file per task and update it when the plan changes instead of adding a copy. Move it to `plans/done/` with its name unchanged once the work is complete. Create missing folders as needed.

Plans are tracked in Git. The planner commits a `ready` plan in a commit of its own: on the task branch after the acceptance tests, because the plan records their commit hash, or on the current branch if there is no task branch. The commit that completes the work also contains the plan with its ticked steps and its move to `plans/done/`. Do not put secrets or personal data into a plan. If a tool requires its own plan location, copy the final plan to `plans/open/`.

The tracked files in `.junie/plans` predate this rule; leave them in place and do not add new plans there.

## Acceptance tests

For every change in behavior, the planner writes the acceptance tests before handing over the plan. The implementer makes them pass and never edits them. Documentation, purely visual changes and refactorings without a change in behavior need none; state the reason in the plan and name the existing tests that must stay green.

1. Create the local branch `task/<topic>` from the current branch and record both names in the plan.
2. Write the tests in the existing test projects, in files of their own. Cover every automatable acceptance criterion, including failure and boundary cases, so that code written only to satisfy one example does not pass. Test observable behavior, not implementation details the plan does not prescribe.
3. If the tests need types or members that do not exist yet, add stubs with the final signatures whose bodies throw `NotImplementedException`. Update all implementers of a changed interface so that the affected projects compile. Do not add any other production code.
4. Run the tests. Each must fail at the expected assertion or stub, not because of its setup. Mark a test that already passes as a regression guard in the plan. All tests that existed before must give their baseline result.
5. Commit only the tests and stubs locally and record the full commit hash and the protected test files in the plan. Do not push or merge this commit before the implementation is complete.

If a test turns out to be wrong, only the planner or reviewer corrects it, in a new commit, and updates the hash in the plan.

The change counts as implemented when all acceptance tests pass unchanged, the existing tests still give their baseline result, and the diff review succeeds. Passing tests alone are not enough. Manual UI checks are separate; see "Verification and handoff".

## Plan format

Start with:

- **Status:** `draft` or `ready`.
- **Recommended implementer:** `Sonnet` or `Opus` for the whole plan, followed by the reason in one sentence. If the user named the implementer, say so instead of giving a reason. Repeat the recommendation when presenting the plan to the user.
- **Goal:** one or two sentences describing the user-visible result.
- **Specification:** path of the feature specification and the numbers of the requirements covered, if one exists.
- **Acceptance criteria:** observable outcomes, including relevant failure and boundary cases.
- **Scope:** exact files or components to change, integration points, and what must remain unchanged. Mark new files explicitly.
- **Assumptions and blockers:** distinguish confirmed facts from assumptions. A `ready` plan has no blocking unknowns.
- **Rules for this task:** copy the relevant rules from `AGENTS.md` into the plan, such as data safety, known build failures and commit rules. A reference alone is not enough.
- **Acceptance tests:** task and base branch, commit hash, protected test files, test names with the criterion each one covers, the expected failure before the implementation, and the command that runs them; or the reason why there are none.
- **Preflight:** exact commands and expected results for the task branch, `git status --short` and the baseline build or tests, including the acceptance tests that must still fail. List existing user changes that must stay untouched.

Then give numbered steps in dependency order, each with a checkbox that the implementer ticks once its check passes. A step has one cohesive outcome and may change several closely related files, such as a view model and its view. The affected projects must compile after every step; state any exception, such as a test that is expected to fail, explicitly. For each step, name the acceptance tests that must pass after it and those that still fail.

### How much code to include

Prescribe as little code as possible. The planner makes the decisions; the implementer writes the code. Describe a change precisely in words by default: the signature, inputs and outputs, behavior in each case, and an existing symbol to follow as a pattern, with its path.

Include code only where words would leave room for a wrong result:

- signatures, contracts and exact strings such as routes, setting names or SQL identifiers;
- short logic whose order or details are critical, such as locking, transactions, disposal or EF migrations;
- calls to an API that is unfamiliar or easily misused and has no example in the repository.

Keep each snippet to the critical lines. Do not include routine code, code the implementer can copy from a named pattern, or whole methods and files when only a part is critical. Acceptance tests already exist as code; refer to them by name instead of repeating them. Describe any additional test in words: name, setup, action and assertions. If a description is ambiguous, sharpen the wording first and add code only if that is not enough.

### Step template

Use this structure for every code step. Omit `Location` for new files and when the symbol named in `Change` makes the place clear, and `Critical code` when words are sufficient.

````markdown
### [ ] Step N: <one outcome>

- **Files:** `<repository-relative path>` (modify | create), one entry per file
- **Read first:** <files and symbols needed for this step only>
- **Location:** <symbol and position, or an anchor `<short existing text that occurs exactly once>` if the symbol is not enough>
- **Change:** <signature, inputs, outputs and behavior in each case>
- **Follow the pattern in:** `<path>`, <symbol>
- **Critical code:**
  ```csharp
  <only the lines that must be exactly like this>
  ```
- **Do not:** <specific likely mistake and why it is wrong>
- **Run:** `<exact command from the repository root>`
- **Expected:** <exit code and concrete result, such as the names of passing or failing tests>
- **If it fails:** <known cause and permitted correction>; otherwise follow the stop rules.
````

### Step rules

- Name required `using` directives and types. Never write placeholders such as `...` inside a code block; say in words where a snippet belongs.
- Locate edits by symbol, never by line number alone. Where the symbol leaves the place open and the place matters, add a short anchor text that occurs once in the file, as it reads after the earlier steps. To replace a member, name it and state whether the whole member or only its body is replaced.
- Make each step self-contained: include the signatures and types it needs and avoid "as above" or "similar to step 2".
- Give one way to do it. Do not list alternatives or use wording such as "if necessary", "implement the UI" or "handle errors".
- Keep background short. Explain a reason only where it prevents a likely mistake.

### Stop rules

Copy these rules into every plan:

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## UI and integration details

When relevant, specify the route or entry point, component hierarchy, layout and responsive behavior; name existing Blazor/Flare components or patterns only after checking them. Describe displayed data, user actions, validation and feedback, including loading, empty, success and error states. State keyboard/accessibility expectations and how subscriptions or other owned resources are disposed. For API or persistence changes, describe the full data flow and all affected contracts, client/server layers and tests; never use a real user database for testing.

## Verification and handoff

- Give the exact commands and expected results for the acceptance tests and the existing tests. For a bug, an acceptance test must reproduce it before the fix when practical.
- The user performs the UI review. List manual UI checks for the user when applicable, separate from the implementer's steps: navigation, interactions, relevant states, keyboard use and representative viewport sizes. State the expected result for each check. The implementer reports them as open; they do not block the commit or moving the plan to `plans/done/`. If the review leads to changes, the user starts a new plan.
- List prerequisites and known build or environment blockers. Do not present guesses as facts: verify every command, dependency and design detail before marking the plan `ready`.
- End a plan for Sonnet with a handover instead of a commit: leave the changes uncommitted, report the changed files and check results, and stop. The reviewer moves the plan to `plans/done/`, commits it together with the changes, merges the task branch into the base branch and then deletes the task branch. For Opus, give the command that moves the plan and the exact commit command with explicit paths, including the old and new path of the plan, the full message and a trailer naming the implementing model. If there is a task branch, also give the commands that merge it into the base branch and then delete it with `git branch -d`.
- Finish with a completion checklist mapping the acceptance criteria to checks. Report anything that could not be verified and why; documentation-only changes do not need a build.

## Check before handoff

The planner checks the finished plan before setting it to `ready`. A full trial implementation is not required.

1. Confirm by search that every path and symbol exists and that every anchor text, where used, occurs exactly once. For symbols and anchors created or changed by an earlier step, check them against that step's description.
2. Walk through the step order: no step may depend on something that a later step introduces, and the affected projects must compile after each step unless the plan states an exception.
3. Run the check commands against the unchanged code where they already apply, and confirm the baseline results stated in the plan.
4. Confirm that the acceptance tests and stubs are committed (the plan follows in its own commit once it is `ready`), that the affected projects compile and that each test fails for the expected reason.
5. Only if the plan contains critical code, such as locking, transactions or migrations: compile that part and run its acceptance tests against it in a separate temporary Git worktree, then remove the worktree.
6. Confirm that every acceptance criterion maps to an acceptance test, another automated check or a manual UI check for the user and that no step requires a decision or further investigation.
7. Confirm that the recommended implementer still fits the finished steps and that its reason is stated.

If a required check is not possible, for example in plan mode, keep the plan at `draft`, state what is unchecked and complete the check before handing it over.
