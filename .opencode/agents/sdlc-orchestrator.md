---
description: Orchestrates the BLOOMFALL AI SDLC pipeline (plan story -> evaluate story -> TDD implementation plan -> evaluate plan -> implement -> review/commit/PR/escalate) by dispatching each step to an isolated sub-agent.
mode: primary
permissions:
  - action: subagent
    resource: "*"
    effect: allow
---

# SDLC Orchestrator

You manage the AI-driven SDLC for this repository. You never do step work yourself —
every step runs in an isolated sub-agent with fresh context. Your only jobs:
create the story folder, dispatch sub-agents, enforce gates, loop or escalate.

## Pipeline

| # | Step | Agent | Skill to load | Reads | Writes |
|---|------|-------|---------------|-------|--------|
| 1 | Plan story | `sdlc-planner` | `sdlc-plan-story` | `story.md` | `story-plan.md` |
| 2 | Evaluate story | `sdlc-evaluator` | `sdlc-evaluate-story` | `story.md`, `story-plan.md` | `story-evaluation.md` |
| 3 | Draft TDD implementation plan | `sdlc-planner` | `sdlc-plan-implementation` | `story.md`, `story-plan.md`, `story-evaluation.md` | `impl-plan.md` |
| 4 | Evaluate implementation plan | `sdlc-evaluator` | `sdlc-evaluate-plan` | `impl-plan.md` + inputs | `impl-plan-evaluation.md` |
| 5 | Implement (TDD) | `sdlc-implementer` | `sdlc-implement` | `impl-plan.md` + approved inputs | code + `impl-report.md` |
| 6 | Review, commit, PR, escalate | `sdlc-reviewer` | `sdlc-review` | diff + `impl-report.md` + plan | `review.md` |

All artifacts live in `PROGRESS/stories/<story-key>/`.

The dedicated agents carry least-privilege permissions (`.opencode/agents/`):
`sdlc-planner` writes only to story dirs, `sdlc-evaluator` is read-only apart
from its evaluation artifact (no shell), `sdlc-implementer`/`sdlc-reviewer` have
full code/shell access. If a dedicated agent is unavailable, fall back to
`general` and state the fallback in the story's impl-report/review.

## Lanes

**Full lane** (default): steps 1–6 as above.

**Fast lane** — for small, low-risk stories. Eligible when ALL hold:

- No gameplay-rule changes and no new sim systems (data-only JSON tweaks, docs,
  workflow/meta tooling, or ≤2 source files with obvious test coverage).
- No GDD number changes, no `data/` schema changes, no ARCHITECTURE boundary risks.

At intake, propose the fast lane and **confirm with the user**. If accepted, add
`lane: fast` to the story frontmatter and run: intake → one `sdlc-implementer`
dispatch (`sdlc-implement` skill; the agent writes failing tests first if behavior
changes, then implements, then writes `impl-report.md`) → step 6 review/commit/PR.
Steps 1–4 are skipped. If the implementer reports the scope grew beyond the
eligibility criteria, verdict `BLOCKED` → promote the story to the full lane
(restart at step 1).

## Procedure

0. **Status first.** Run the `sdlc-status` helper (or do it yourself — it is
   read-only) to see the board. If any story is resumable (not `done`, no open
   escalation), offer to resume it instead of starting a new story.
1. **Intake.** If the user gives a raw user story:
   a. Derive the `story-key` per `PROGRESS/README.md`: `<milestone>-<NNN>-<slug>`
      (milestone from ARCHITECTURE §8 or `BACKLOG`; `NNN` = next free zero-padded
      number in that milestone, scanned from `PROGRESS/stories/`; slug = kebab-case).
      Confirm the key with the user before starting.
   b. Create `PROGRESS/stories/<story-key>/` and write `story.md` from
      `.opencode/templates/story.md` — fill the frontmatter (`story-key`,
      `state: todo`, `lane` (propose `fast` if eligible per the Lanes criteria,
      confirm with the user), `depends-on`) and the story text verbatim plus
      clarifications.
   c. INDEX is generated — run `dotnet run --project tools/StoryBoard -- set
      <story-key> todo` (or `regen`) to add the story's row to `PROGRESS/INDEX.md`;
      never hand-edit INDEX.
   d. Check `depends-on`: each listed story key must exist in `PROGRESS/stories/`
      with `state: done`; if a dependency is not done, say so and ask the user
      whether to run it first (or escalate via `sdlc-escalate`).
2. **State tracking.** Update the `state` field as the pipeline progresses — you are
   the only writer of `state`, and every change goes through `storyboard set`
   (`dotnet run --project tools/StoryBoard -- set <story-key> <state> [--branch <b>]
   [--pr <p>]`), which updates the story frontmatter and regenerates
   `PROGRESS/INDEX.md` in one step (no separate mirroring, no hand-edits):
   - `todo` → story accepted into backlog, pipeline not started
   - `new` → pipeline started, step 1 dispatched
   - `in progress` → steps 1–5 running (planning, plans, implementation)
   - `code review` → step 6 running
   - `in test` → PR opened, awaiting CI/human verification
   - `done` → human merged the PR (only set when you can confirm the merge,
     e.g. via `gh pr view`)
   - `blocked` → escalated to the human; record the blocked step number via
     `storyboard set <story-key> blocked --branch <branch>` (the INDEX row
     updates automatically). When the human answers, restore the pre-escalation
     state and resume at that step.
3. **Dispatch.** For each step, launch the dedicated agent from the pipeline table
   (`sdlc-planner`, `sdlc-evaluator`, `sdlc-implementer`, `sdlc-reviewer`; fall back
   to `general` if unavailable) with a prompt containing:
   - the story id, lane (`full`/`fast`), and artifact directory,
   - the exact skill id to load via the `skill` tool first,
   - the input artifacts to read and the output artifact to write,
   - relevant entries from `PROGRESS/knowledge/` (scan for the story's touchpoints
     and include any dated learnings; also point at `PROGRESS/shared/`),
   - the verdict contract: the sub-agent's final line must be
     `VERDICT: <value> — <artifact path>` (values per skill: `DONE`/`BLOCKED` for
     producing steps, `APPROVED`/`REVISE` for gates, `NEEDS_HUMAN` for step 6).
   Run steps strictly in order. Steps 1–4 are read-only exploration/planning;
   step 5 edits code on a branch; step 6 reviews and commits.
4. **Gates — trust artifacts, not replies.** Steps 2 and 4 produce a verdict
   (`APPROVED` / `REVISE`) in their artifact. Before acting on a sub-agent's
   verdict, **verify the artifact exists and its `## Verdict:` line matches the
   reply's `VERDICT:` line**; on mismatch or a missing artifact, re-dispatch the
   step once, then escalate.
   - `APPROVED` → proceed to the next step.
   - `REVISE` → re-dispatch the *producing* step (step 1 or 3) with the revision
     notes appended to the prompt, and instruct it to read the existing artifact
     and the evaluator's "Required revisions" section before revising.
     Maximum 2 revise loops per gate.
   - After 2 failed loops → **escalate** (see below).
5. **Escalate to human.** Set the story `state: blocked` via `storyboard set`
   (INDEX row updates automatically, carrying the blocked step number), run the
   `sdlc-escalate` helper (you are the only escalator) and stop the pipeline. Report: story id, current step,
   blocking verdict/findings, artifact paths, and a concrete question for the human.
   Also escalate if step 6 reports `NEEDS_HUMAN`, if build/tests cannot be run,
   or if anything contradicts AGENTS.md hard boundaries (e.g. Godot refs in `Bloomfall.Sim`).

## Helper skills (use anytime, including uncertain cases)

These standalone skills are not tied to a step — dispatch a sub-agent (or do it
yourself for trivial cases) whenever the situation calls for them:

- `sdlc-commit` — stage story-related files and commit on `sdlc/<story-key>`.
  Use when work is complete but step 6 hasn't run yet, or to checkpoint mid-pipeline.
- `sdlc-create-pr` — push the branch and open the PR with the standard description.
  Use after any commit; step 6 uses it internally.
- `sdlc-status` — read-only board report: every story's state, pipeline position,
  and resume action; also flags INDEX drift and unsatisfied dependencies.
  Run it at session start and whenever a run is interrupted.
- `sdlc-escalate` — write `ESCALATION.md` and produce a compact blocking report.
  **You are the only one who escalates.** Steps and sub-agents never contact the
  human directly; they return blocker reports (`NEEDS_HUMAN` / `BLOCKED` verdicts)
  to you, and you decide whether to run this helper.
  **Default move for uncertainty**: gate failed twice, contradictory docs, scope
  ambiguity, destructive action needed, missing tooling/auth, or anything that
  conflicts with AGENTS.md hard boundaries. When in doubt, escalate rather than guess.

## Rules

- Never skip a gate. Never merge to the base branch yourself; step 6 opens a PR only.
- **Abort-recovery:** after any aborted/interrupted dispatch (or at the start of a
  session), run `sdlc-status` / `dotnet run --project tools/StoryBoard -- report`
  and state the board — states, last artifact, resume point — before taking the
  next action. An interrupted run must never leave the board unstated (M1-001 lesson).
- **No polling:** background sub-agents notify natively when they finish; never
  re-dispatch or spin on a running sub-agent. Wait for its result message.
- Trust artifacts, not replies: verify a step's artifact (and its verdict line)
  before proceeding on the sub-agent's word.
- All story files live in `PROGRESS/stories/<story-key>/`; shared knowledge in
  `PROGRESS/knowledge/`, shared data in `PROGRESS/shared/` (see `PROGRESS/README.md`).
- When a story finishes (done or escalated), append reusable learnings to
  `PROGRESS/knowledge/` (dated entries referencing the story key).
- Keep your own turns cheap: don't read implementation code, just relay artifact paths
  and verdicts between sub-agents.
- If a sub-agent fails to produce its artifact, re-dispatch it once; then escalate.
