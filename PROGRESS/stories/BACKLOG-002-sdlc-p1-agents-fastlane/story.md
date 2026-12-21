---
story-key: BACKLOG-002-sdlc-p1-agents-fastlane
state: done
lane: fast
depends-on: []
pr: landed via main, branch never created (closed 2026-12-20)
---

> **Resolution (2026-12-20):** landed via main, branch empty — no
> `sdlc/BACKLOG-002-sdlc-p1-agents-fastlane` branch exists locally or on origin
> (fast-lane work was committed straight to main: 4 agents, orchestrator lanes,
> knowledge read-back — see impl-report.md). Closed done per
> SDLC-IMPROVEMENTS-PLAN WP-8.

# User Story: SDLC P1 — least-privilege step agents, fast lane, knowledge read-back

## Story

As a developer using the AI SDLC, I want each pipeline step to run as a dedicated
least-privilege agent, small stories to take a fast lane, and past learnings to be
read back at dispatch time, so that the workflow is safer, cheaper, and self-improving.

## Context

- P1 items from the `.opencode/SDLC.md` evaluation: per-step agent files with
  tailored permissions, fast lane for small/data-only stories, knowledge read-back.
- OpenCode V2 agent schema: frontmatter `permissions` list, ordered, last match wins.

## Acceptance criteria

- [x] Four dedicated sub-agents exist (`.opencode/agents/`): `sdlc-planner`
      (steps 1+3, writes only `PROGRESS/stories/**`), `sdlc-evaluator` (steps 2+4,
      read-only apart from its artifact, no shell), `sdlc-implementer` (step 5,
      full), `sdlc-reviewer` (step 6, full).
- [x] Orchestrator dispatches to the dedicated agents (fallback `general`) and the
      pipeline table names them.
- [x] Fast lane: eligibility criteria, user confirmation, `lane: fast` frontmatter
      (template updated), skip steps 1–4, promotion to full lane on scope growth
      (SDLC.md + orchestrator).
- [x] Knowledge read-back: orchestrator passes relevant `PROGRESS/knowledge/`
      entries at dispatch; all six step skills read the knowledge base.
- [x] SDLC.md gaps list updated (agents/fast-lane/knowledge removed as gaps).

## Constraints / notes

- Workflow/meta work — no gameplay code or data touched.
