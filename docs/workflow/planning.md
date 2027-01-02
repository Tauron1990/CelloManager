# Workflow: design, acceptance tests and plan

Phases 2 to 4 of [Workflow.md](../../Workflow.md). Read this file before preparing an implementation plan or acceptance tests, together with [Plan.md](../../Plan.md), the template of a plan. Whoever only implements a plan does not need it.

## Phase 2: Investigate and design

**Goal:** make every design decision, so that none is left to the implementer.

**Skills and references**

- `rider-skills:navigating-code` together with [.agents/skills/jetbrains-rider/SKILL.md](../../.agents/skills/jetbrains-rider/SKILL.md): find symbols, callers and implementations. Use text search if Rider is not available.
- [docs/service-specification.md](../service-specification.md): for every new or changed service.
- `flare-blazor`: for every change to the UI; do not write the Flare API from memory.
- Context7: for the API, options or version of any other library you are not sure about.
- `entity-framework-core` and `optimizing-ef-core-queries` in `Src/CelloManager.Data/.agents/skills`: for entities, migrations and queries. Read their `SKILL.md` directly.
- `smooth-ux:smooth-ux` and `frontend-ui-engineering:frontend-ui-engineering`: written for React. Use only their principles for feedback and accessibility. Do not adopt optimistic list updates: changed state reaches the view models only through the event stream.

### Plan with a subagent

If phase 1 produced or extended a specification, one subagent carries out phases 2 to 4 and is the planner in the sense of this file and `Plan.md`. Otherwise the main session is the planner.

1. The main session checks that the specification or the affected requirements are `approved` and committed.
2. It starts one new subagent (Agent tool, type `general-purpose`, not a fork) without setting `model`, so that it uses the model of the main session. The assignment contains:
   - the path of the specification, the requirements to plan and the current branch;
   - the instruction to read `Workflow.md`, this file, `Plan.md` and the specification first (of `jobs.md` only the parts named in `AGENTS.md`), and to follow phases 2 to 4 with their skills; `AGENTS.md` only if the agent does not load it by itself, as subagents of Claude Code do through `CLAUDE.md`;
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

**Goal:** a plan that the implementer can carry out without this conversation. Write and structure it according to [Plan.md](../../Plan.md).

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
