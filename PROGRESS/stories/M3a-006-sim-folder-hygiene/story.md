---
story-key: M3a-006-sim-folder-hygiene
state: code review
lane: fast
lane-rationale: "WP-6: pure file moves (ToolCatalog.cs -> Tools/, SampleRack.cs -> Grafting/) + namespace alignment; ripple is mechanical using-edits (glue, Q4 YES); no rule/data/RunState-shape change (Q2-Q4 YES); existing 284+ suite covers it (Q5 YES); zero behavior diff mechanically verifiable. Q1 counted as 2 declared source touchpoints; using-ripple is glue."
depends-on: []
branch: sdlc/M3a-006-sim-folder-hygiene
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/23
---

# User Story: Sim folder hygiene — layout matches ARCHITECTURE §2

## Story

As a developer, I want `src/Bloomfall.Sim` folder layout to match ARCHITECTURE §2 so
the spec stays trustworthy as a navigation map and later milestones land where the doc
says they will.

## Context

- Audit finding D5: drift from ARCH §2 layout —
  - `Tools/` exists but `ToolCatalog.cs` lives in `Economy/`.
  - `Grafting/` contains only `CodexLog.cs`; `SampleRack.cs` lives in `Economy/`
    (spec puts it under Grafting/).
  - `Boss/` and `Mutation/` are empty directories (filled by M3a-004 / M5 respectively).
- Pure move/refactor story — no behavior changes, no API changes.

## Acceptance criteria (draft — refined in step 1)

- [ ] `ToolCatalog.cs` → `Tools/` (namespace-adjusted if needed).
- [ ] `SampleRack.cs` → `Grafting/`.
- [ ] `Boss/`, `Mutation/` either get a placeholder README-ish doc comment file or are
      removed until M3a-004/M5 fill them (decide in plan; prefer keeping with a stub).
- [ ] `dotnet build BLOOMFALL.sln` green; all 284+ tests green; zero behavior diffs
      (no sim logic touched).
- [ ] ArchitectureTests (if they assert layout) updated.

## Constraints / notes

- Keep namespaces stable if other projects reference them, or update all references.
- Fast lane candidate: pure refactor, mechanically verifiable.