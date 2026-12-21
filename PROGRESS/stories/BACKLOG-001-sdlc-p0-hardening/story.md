---
story-key: BACKLOG-001-sdlc-p0-hardening
state: done
depends-on: []
branch: sdlc/BACKLOG-001-sdlc-p0-hardening
pr: landed via main, branch empty (closed 2026-12-20)
---

> **Resolution (2026-12-20):** landed via main, branch empty of unmerged work —
> `sdlc/BACKLOG-001-sdlc-p0-hardening` (71f2b1c) is an ancestor of main; the
> deliverables (.opencode skills/CI/arch guards) shipped on main. Closed done per
> SDLC-IMPROVEMENTS-PLAN WP-8. Branch deleted; remote branch never existed.

# User Story: SDLC P0 hardening — verdict contract, status/resume, CI, architecture guards

## Story

As a developer using the AI SDLC, I want the pipeline's trust boundaries enforced
by artifacts and mechanical checks, so that verdicts, boundaries, and determinism
don't depend on sub-agent politeness.

## Context

- `.opencode/SDLC.md` evaluation (P0 batch): verdict contract, resume/status,
  CI, mechanical enforcement of AGENTS.md hard boundaries.
- AGENTS.md hard boundaries: Sim = net8.0 zero Godot; numbers in `data/`;
  seeded Rng streams; no transcendentals in rule code; `RunState` serializable.

## Acceptance criteria (draft — refined in step 1)

- [x] Every skill ends with a strict `VERDICT: <value> — <artifact path>` line;
      orchestrator verifies artifacts before acting on verdicts.
- [x] `sdlc-status` helper skill exists; `blocked` state added to the state
      machine (template, PROGRESS/README, SDLC.md, orchestrator).
- [x] `.github/workflows/ci.yml` builds the solution and runs sim tests on PRs/main.
- [x] `ArchitectureTests` enforce: no Godot refs in Sim, no `System.Random`,
      no transcendentals, `data/` JSON parses with expected top-level shape.
- [x] `SimTests` cover same-seed identical state and `RunState` JSON round-trip.
- [x] `dotnet build BLOOMFALL.sln` and `dotnet test` pass locally.

## Constraints / notes

- Workflow/meta work — no gameplay code touched; Sim contracts unchanged.