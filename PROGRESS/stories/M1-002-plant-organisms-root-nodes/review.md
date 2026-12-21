---
story-key: M1-002-plant-organisms-root-nodes
step: 6
subject: impl-report.md + impl-plan.md + impl-plan-evaluation.md
subject-revision: 6ce0853 + c781d39c + 0097aecf + b735bf82
produced-at: 2026-12-21 14:48
---

# Review: M1-002-plant-organisms-root-nodes

## Verdict: APPROVED

Reviewed the full working-tree diff (20 files) against the approved plan
(`impl-plan.md`, eval APPROVED at `b735bf82`) and the impl report
(`impl-report.md`, sha256 prefix `c781d39c`). All ten acceptance criteria are
covered by named tests; implementation matches the pinned validation order and
the plan's cycles.

## Findings

- **No BLOCKER / MAJOR findings.**
- MINOR (note only, not blocking): `impl-report.md` claims `PROGRESS/INDEX.md` +
  `story.md` frontmatter were "untouched per board rules", but the working tree
  carries orchestrator-made `storyboard set` changes (`state: todo → in progress`
  in both). These are legitimate board transitions and are committed with the
  story; the report's claim is simply stale wording.
- NIT: pre-existing CS8600 nullability warning at `Sim.cs:109` (M1-001 knowledge
  #7) remains out of scope as pinned (plan Risk 9); the incremental build in this
  review reported 0 warnings.
- Conventions check: `Bloomfall.Sim` net8.0 with zero Godot refs (new
  `FrameCatalog`/`OrganCatalog`/`GameCommand` are pure BCL + existing sim types);
  numbers live in `data/` JSON (additive `sap_cost`/`dmg`/`rate`, no hardcoded
  40 in sim code — Stalk 60 test proves data-drivenness); no unseeded `Random`,
  no RNG drawn in the planting path (§3.14, pinned by
  `SameSeed_SameCommandSequence_IdenticalState`); `RunState.Organisms` is a
  `List<Organism>` with `{ get; set; }` properties + `Vec2i Tile` (no
  `Dictionary<Vec2i,…>` keys) and passes the System.Text.Json round-trip test;
  `data/` ↔ `src/Bloomfall.Game/res/data` verified identical via `diff -r` after
  SyncData; no `.tscn` changes; no scope creep (Game project untouched, combat
  deferred to M1-003 as planned).

## Verification

Re-run independently at review time (2026-12-21 14:44–14:48):

| Command | Result |
|---|---|
| `dotnet build BLOOMFALL.sln` | Build succeeded — 0 warnings, 0 errors |
| `dotnet test tests/Bloomfall.Sim.Tests` | **108/108 passed** (78 pre-existing + 30 new) |
| `dotnet test tests/Bloomfall.Game.Tests` | **19/19 passed** |
| `dotnet test tests/Bloomfall.Tool.Tests` | **56/56 passed** |
| Godot headless smoke (SyncData → `dotnet build src/Bloomfall.Game` → `--headless .`, 12 s cap) | Boot seeded, phase=Scouting, `Bloomfall sim tick` advancing through tick 660; 0 matches for `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`; engine killed while running (exit 143 — expected timeout-kill) |
| `diff -r data src/Bloomfall.Game/res/data` | In sync |
| `gh pr checks` (best effort) | `build-test` / `data-sync` / `godot-boot` all **pending** at review time — not blocking; CI result to be watched on PR #7 |

## Commit

- `aeb08f5` — `feat(sim): frame/organ catalogs + PlantOrganism on Root Nodes (M1-002-plant-organisms-root-nodes)` (20 files: sim code, data + res/data copies, 30-test PlantingTests suite, EconomyTests helper patch, all story artifacts, board state).
- Follow-up commit: this `review.md` (docs).

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/7 (base `main`, head
`sdlc/M1-002-plant-organisms-root-nodes`; not merged — human reviews/merges).

## Escalation

None — no BLOCKER/MAJOR findings, PR created.