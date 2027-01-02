# Workflow: brainstorm and specify

Phase 1 of [Workflow.md](../../Workflow.md). Read it before brainstorming a change with the user and before writing or changing a feature specification.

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
- Copy [docs/features/_template.md](../features/_template.md) to `docs/features/<short-kebab-case-feature>.md`, without a date in the name, and keep one file per feature. Write it in German, because it is the interface between the user and the agents; keep the file name, status values, marks, requirement numbers and code identifiers as in the template.
- Create the draft while brainstorming a feature with the user, as soon as it is clear that the feature needs a specification, and keep it up to date during the conversation. Record the results, not the course of the conversation; do not write a separate brainstorming document.
- Record seriously considered but rejected alternatives with the reason under "Entscheidungen". Do not propose a rejected alternative again unless the reason no longer applies.
- Start with `Status: draft`. Only the user's approval changes it to `approved`, and only when no open questions remain. Commit the approved specification before the plan. The reviewer sets it to `implemented` as described under "Final review" in [Workflow.md](../../Workflow.md).
- When extending an `implemented` feature, keep its status and mark each new or changed requirement with `(draft)` or `(approved)` after its number; the same approval rule applies. For a changed requirement, keep the current text until the change is built. The reviewer removes the marks on completion.
- Do not write a `ready` plan for a feature or requirement that is still a `draft`.
- The plan names the specification and the requirements it covers, and copies those requirements, translated into English without changing their meaning, into its acceptance criteria so that the implementer needs only the plan. The specification does not link to plans, because their path changes on completion.
- If planning or implementation shows that the specification is wrong or incomplete, ask the user and correct the specification first, then the plan.

**Done when** the user has approved the specification, it is committed and the implementation has been started, or the user has agreed to the approach if no specification is needed.
