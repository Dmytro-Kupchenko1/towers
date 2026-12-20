---
story-key: BACKLOG-001-sdlc-p0-hardening
state: in progress
depends-on: []
---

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