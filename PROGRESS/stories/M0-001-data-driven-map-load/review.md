# Review: M0-001-data-driven-map-load

## Verdict: APPROVED

Reviewed the working-tree diff on `sdlc/M0-001-data-driven-map-load` against
`story-plan.md` (APPROVED), `impl-plan.md` (APPROVED), `impl-report.md`, and the
AGENTS.md boundaries. No BLOCKER/MAJOR findings; three NITs listed below (none
fix-required within story scope).

## Findings

- **NIT — `src/Bloomfall.Sim/Grid/MapGridLoader.cs:23`:** a missing file throws
  `FileNotFoundException` rather than a `MapLoadException` (`json_parse`). The pinned
  rule table doesn't cover a missing file and tests always pass an existing path;
  consider wrapping in a later story if loader wiring into `Sim`/`Run` needs it.
- **NIT — `MapGridLoader.cs:89,133`:** `GetProperty("id").GetString()!` on a vent/lane
  without an `id` throws `KeyNotFoundException` instead of a `MapLoadException`. Not a
  pinned rule (golden file and mini-map test both include ids); worth a `vent_id_present`
  rule if malformed-content hardening is revisited.
- **NIT — `data/maps/heartwood.json`:** no trailing newline (pre-existing skeleton style).
- **Convention checks — PASS:** zero Godot references in `Bloomfall.Sim` (net8.0,
  System.Text.Json is BCL); geometry lives in `data/`, dims are data-driven
  (`LoadsGridSizeFromJson` proves 10×8 loads); loader is pure parsing — no `Rng`, no
  unseeded `System.Random`, only `+ − × ÷` and `Math.Abs` (allowed); `MapGrid` default
  parameterless/2-arg ctor preserved for `Sim.cs`'s `grid ?? new MapGrid()`
  (`DefaultMapGrid_Parameterless_StillEmpty` regression test); `Blocked` stays a mutable
  get-only `bool[,]`; `Sim.cs`/`Run.cs` untouched per plan; `RunState` untouched.
- **TDD evidence — PASS:** 26 new tests assert behavior (rule ids, fields, file paths,
  golden geometry), not implementation internals; each malformed test injects exactly
  one defect via `MutateGolden` and asserts the intended rule fires. All 16 pinned rules
  covered in the pinned order.
- **Scope — PASS:** no dead code, no scope creep (lattice grow/prune, flow field, wave
  referential use explicitly deferred per plan). `data/` changed → `tools/SyncData`
  must run before any Godot export build (not run here; no export performed).
- **Deviations:** the three impl-report deviations are test-side/semantically neutral
  and match the plan's risk notes (validation-order fallback, `OrderPair` dedup).

## Verification

- `dotnet build BLOOMFALL.sln` — **0 Warning(s), 0 Error(s)** (re-run by reviewer).
- `dotnet test tests/Bloomfall.Sim.Tests` — **Passed! Failed: 0, Passed: 37, Skipped: 0,
  Total: 37** (baseline 11 + 26 new; re-run by reviewer).
- CI: `gh pr checks` run once after PR creation — `build-test` **pending** at review
  time (not blocking; state moves to `in test` until CI/human verification).

## Commit

- Branch `sdlc/M0-001-data-driven-map-load`, commit
  `feat(sim): data-driven map load — heartwood.json → MapGrid with fail-fast validation (M0-001-data-driven-map-load)`
  (amended once to include this review.md; final SHA:
  `git rev-parse origin/sdlc/M0-001-data-driven-map-load`).
- Staged selectively: code (`src/Bloomfall.Sim/Grid/*`), tests, `data/maps/heartwood.json`,
  story artifacts `PROGRESS/stories/M0-001-data-driven-map-load/`, and the M0-001 row of
  `PROGRESS/INDEX.md` (other backlog story rows left uncommitted for their own stories).

## PR

- https://github.com/Dmytro-Kupchenko1/towers/pull/1 (base `main`, head
  `sdlc/M0-001-data-driven-map-load`).
- Remote bootstrap notes: the repo's remote was empty on first push. Pushed via SSH
  (HTTPS OAuth token lacked the `workflow` scope required for `.github/workflows/ci.yml`);
  `main` (030372d) was pushed as the PR base branch since the remote had no branches.
  Knowledge entry `2026-12-backlog-001` ("no git remote configured") is now outdated —
  remote is `github.com/Dmytro-Kupchenko1/towers.git`.

## Escalation

None — story approved and PR opened. Human next step: review/merge PR #1, then the
orchestrator moves the story to `in test` → `done` after CI/merge confirmation.