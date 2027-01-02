# Implementation planning guide

This guide is the template for writing and structuring an implementation plan. [Workflow.md](Workflow.md) describes when a plan is needed and how it is implemented, [planning.md](docs/workflow/planning.md) the steps before and after writing it, where it is stored and how it is checked.

Write for an implementer who has the repository but not your investigation or assumptions. Omit irrelevant steps and do not expand the scope.

Write plans in English: it matches the code and the repository rules.

Recommend one implementer for the whole plan as described under "Recommended implementer" in [planning.md](docs/workflow/planning.md), unless the user names one. Claude Sonnet is the minimum: write every plan so that Sonnet can implement it reliably, and do not add detail that only a smaller model would need. Whichever model it is, the planner does the investigation, design and decisions. The implementer reads the named files, applies existing patterns and writes routine code on its own, but must not have to make design decisions. A smaller task may have fewer steps, but never less clear ones.

## Plan format

Start with:

- **Status:** `draft` or `ready`.
- **Recommended implementer:** `Sonnet` or `Opus` for the whole plan, followed by the reason in one sentence. If the user named the implementer, say so instead of giving a reason. Repeat the recommendation when reporting the plan.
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
- The main session checks the UI in phase 7 of [Workflow.md](Workflow.md). List the UI checks when applicable, separate from the implementer's steps: navigation, interactions, relevant states, keyboard use and representative viewport sizes. State the expected result for each check. Mark those that an agent cannot perform; they are listed in the final report. The implementer reports all of them as open; they do not block the commit or moving the plan to `plans/done/`.
- List prerequisites and known build or environment blockers. Do not present guesses as facts: verify every command, dependency and design detail before marking the plan `ready`.
- End every plan with a handover instead of a commit, whatever the implementer: leave the changes uncommitted, report the changed files and check results, and stop. The reviewer completes the change as described in phases 6 to 8 of [Workflow.md](Workflow.md). Give the reviewer the full commit message, including a trailer naming the implementing model.
- Finish with a completion checklist mapping the acceptance criteria to checks. Report anything that could not be verified and why; documentation-only changes do not need a build.
