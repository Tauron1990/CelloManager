# Implementation planning guide

Use this guide when preparing an implementation plan. Write for an implementer who has the repository but not your investigation or assumptions. Omit irrelevant steps and do not expand the scope.

Unless the user names another implementer, assume a small local model such as Qwen3.5-9B (Q4_K_M): it follows exact instructions, but must not have to investigate, design or choose between options. The planner does that work. A smaller task may have fewer steps, but never less precise ones.

## Before writing the plan

1. Extract the requested outcome, constraints and acceptance criteria. Separate facts from assumptions; ask a focused question if a decision is essential and cannot be inferred safely.
2. Inspect the relevant files, callers, existing UI patterns and tests. Use actual repository paths and symbols; do not invent APIs, components, routes or commands.
3. Identify affected layers and dependencies, including shared contracts, client proxies, host endpoints and persistence when applicable. Preserve data safety and other rules in `AGENTS.md`.
4. Choose the smallest change that satisfies the request. Record anything deliberately out of scope and any known blocker.
5. Resolve every open question yourself or ask the user. A plan with an unresolved decision is a draft: mark it `Status: draft` and do not hand it over.
6. Decide whether the task suits a small model. Concurrency, EF migrations, service lifetimes and open-ended UI design are suitable only if the plan contains the critical code and the planner has compiled and tested it. Otherwise state `Implementer: stronger model required` at the top of the plan.

## Where plans are stored

Save every implementation plan as a Markdown file in the repository-root folder `plans`:

- `plans/open/` holds plans that are waiting for implementation or in progress.
- `plans/done/` holds plans whose changes are implemented, verified and committed.

Name the file `YYYY-MM-DD-<short-kebab-case-topic>.md`, using the creation date and an English topic, for example `plans/open/2026-12-29-prevent-duplicate-orders.md`. Use one file per task and update it when the plan changes instead of adding a copy. Move it to `plans/done/` with its name unchanged once the work is complete. Create missing folders as needed.

The `plans` folder is excluded through `.gitignore`: plans are local working documents. Never commit them or force-add them, and do not reference them from committed files or commit messages. If a tool requires its own plan location, copy the final plan to `plans/open/`.

The tracked files in `.junie/plans` predate this rule; leave them in place and do not add new plans there.

## Plan format

Start with:

- **Status and implementer:** `draft` or `ready`, and the intended implementer.
- **Goal:** one or two sentences describing the user-visible result.
- **Acceptance criteria:** observable outcomes, including relevant failure and boundary cases.
- **Scope:** exact files or components to change, integration points, and what must remain unchanged. Mark new files explicitly.
- **Assumptions and blockers:** distinguish confirmed facts from assumptions. A `ready` plan has no blocking unknowns.
- **Rules for this task:** copy the relevant rules from `AGENTS.md` into the plan, such as data safety, known build failures and commit rules. A reference alone is not enough.
- **Preflight:** exact commands and expected results for the branch, `git status --short` and the baseline build or tests. List existing user changes that must stay untouched.

Then give numbered steps in dependency order, each with a checkbox that the implementer ticks once its check passes. A step changes one file with one cohesive outcome. The affected projects must compile after every step; state any exception, such as a test that is expected to fail, explicitly.

### How much code to include

Prescribe as little code as possible. The planner makes the decisions; the implementer writes the code. Describe a change precisely in words by default: the signature, inputs and outputs, behavior in each case, and an existing symbol to follow as a pattern, with its path.

Include code only where words would leave room for a wrong result:

- signatures, contracts and exact strings such as routes, setting names or SQL identifiers;
- short logic whose order or details are critical, such as locking, transactions, disposal or EF migrations;
- calls to an API that is unfamiliar or easily misused and has no example in the repository.

Keep each snippet to the critical lines. Do not include routine code, code the implementer can copy from a named pattern, or whole methods and files when only a part is critical. For tests, give the name, setup, action and assertions in words. If a description is ambiguous, sharpen the wording first and add code only if that is not enough.

### Step template

Use this structure for every code step. Omit `Location` for new files and `Critical code` when words are sufficient.

````markdown
### [ ] Step N: <one outcome>

- **File:** `<repository-relative path>` (modify | create)
- **Read first:** <files and symbols needed for this step only>
- **Location:** <symbol>, at the anchor `<short existing text that occurs exactly once>` (insert before | insert after | replace <exact extent>)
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
- Locate edits by exact text that occurs once in the file, never by line number alone. If an earlier step changes the same place, quote the text as it reads after that step.
- Keep anchors short, usually one line. To replace a member, name it and state whether the whole member or only its body is replaced.
- Make each step self-contained: include the signatures and types it needs and avoid "as above" or "similar to step 2".
- Give one way to do it. Do not list alternatives or use wording such as "if necessary", "implement the UI" or "handle errors".
- Keep background short. Explain a reason only where it prevents a likely mistake.

### Stop rules

Copy these rules into every plan:

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If the anchor text is missing or occurs more than once, stop and report. Do not guess another location.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete a test to make it pass unless the step says so.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## UI and integration details

When relevant, specify the route or entry point, component hierarchy, layout and responsive behavior; name existing Blazor/Flare components or patterns only after checking them. Describe displayed data, user actions, validation and feedback, including loading, empty, success and error states. State keyboard/accessibility expectations and how subscriptions or other owned resources are disposed. For API or persistence changes, describe the full data flow and all affected contracts, client/server layers and tests; never use a real user database for testing.

## Verification and handoff

- List focused automated tests to add or update, their key assertions and exact commands with expected results. For a bug, include a reproduction that fails before the fix when practical.
- Give manual UI checks when applicable: navigation, interactions, relevant states, keyboard use and representative viewport sizes. State the expected result for each check.
- List prerequisites and known build or environment blockers. Do not present guesses as facts: verify every command, dependency and design detail before marking the plan `ready`.
- End a plan for a small model with a handover instead of a commit: leave the changes uncommitted, report the changed files and check results, and stop. The reviewer commits and moves the plan to `plans/done/`. For other implementers, give the exact commit command with explicit paths, the full message and a trailer naming the implementing model.
- Finish with a completion checklist mapping the acceptance criteria to checks. Report anything that could not be verified and why; documentation-only changes do not need a build.

## Check before handoff

The planner checks the finished plan before setting it to `ready`. A full trial implementation is not required.

1. Confirm by search that every path and symbol exists and that every anchor text occurs exactly once. For anchors created or changed by an earlier step, check them against that step's description.
2. Walk through the step order: no step may depend on something that a later step introduces, and the affected projects must compile after each step unless the plan states an exception.
3. Run the check commands against the unchanged code where they already apply, and confirm the baseline results stated in the plan.
4. Only if the plan contains critical code, such as locking, transactions or migrations: compile and test that part in a separate temporary Git worktree, then remove the worktree.
5. Confirm that every acceptance criterion maps to a check and that no step requires a decision or further investigation.

If a required check is not possible, for example in plan mode, keep the plan at `draft`, state what is unchecked and complete the check before handing it over.
