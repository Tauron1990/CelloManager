# Implementation planning guide

Use this guide when preparing an implementation plan. Write for an implementer who has the repository but not your investigation or assumptions. Adapt the level of detail to the task; do not require irrelevant steps or expand its scope.

## Before writing the plan

1. Extract the requested outcome, constraints and acceptance criteria. Separate facts from assumptions; ask a focused question if a decision is essential and cannot be inferred safely.
2. Inspect the relevant files, callers, existing UI patterns and tests. Use actual repository paths and symbols; do not invent APIs, components, routes or commands.
3. Identify affected layers and dependencies, including shared contracts, client proxies, host endpoints and persistence when applicable. Preserve data safety and other rules in `AGENTS.md`.
4. Choose the smallest change that satisfies the request. Record anything deliberately out of scope and any known blocker or unresolved decision.

## Plan format

Start with:

- **Goal:** one or two sentences describing the user-visible result.
- **Acceptance criteria:** observable outcomes, including relevant failure and boundary cases.
- **Scope:** exact files or components to change, integration points, and what must remain unchanged. Mark new files explicitly.
- **Assumptions and blockers:** distinguish confirmed facts from assumptions; specify how to resolve any blocking unknown rather than guessing.

Then give numbered steps in dependency order. Each step should be small enough to implement and check independently, with one cohesive outcome. For each step include:

- **Location:** exact repository-relative file path and relevant component, method or section; say whether to create or modify it.
- **Action:** concrete changes, expected inputs and outputs, and how the change connects to existing code. Name the existing pattern or API to reuse when applicable.
- **Check:** an observable result or focused test that confirms this step; state prerequisites if it depends on an earlier step.

Avoid vague instructions such as “implement the UI” or “handle errors.” Split large steps into smaller ones. Do not prescribe unnecessary code or repeat existing architecture; provide enough specifics that the implementer need not make unstated design decisions.

## UI and integration details

When relevant, specify the route or entry point, component hierarchy, layout and responsive behavior; name existing Blazor/Flare components or patterns only after checking them. Describe displayed data, user actions, validation and feedback, including loading, empty, success and error states. State keyboard/accessibility expectations and how subscriptions or other owned resources are disposed. For API or persistence changes, describe the full data flow and all affected contracts, client/server layers and tests; never use a real user database for testing.

## Verification and handoff

- List focused automated tests to add or update, their key assertions and exact commands when known. For a bug, include a reproduction that fails before the fix when practical.
- Give manual UI checks when applicable: navigation, interactions, relevant states, keyboard use and representative viewport sizes. State the expected result for each check.
- List prerequisites and known build or environment blockers. If a command, dependency or design detail is unverified, mark it as such and specify the next investigation; do not present guesses as facts.
- Finish with a completion checklist mapping the acceptance criteria to checks. Report anything that could not be verified and why; documentation-only changes do not need a build.