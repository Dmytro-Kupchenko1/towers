# Review: M0-002-flow-field-enemy-march

## Verdict: APPROVED

## Findings

No BLOCKER or MAJOR findings. The diff matches the approved story plan (10 ACs) and the
approved impl plan; all recorded deviations are consistent with the plan's own pinned spec.

- **MINOR — test-name drift (cycle 7):** the plan pinned
  `EnemyMarchTests.SealedNorthLane_EnemiesBeelineAndStillLeak`; the delivered test is
  `SealedColumn_March_BeelinesDownColumnThroughWall` (same file). Covered by impl-report
  deviation 2 (pinned names revised); behavior is pinned identically (unreachable vent
  sentinel, first crossing at tick 20 on sealed tile [12,1], leak pins 160/309 → Sap 88).
  No action needed.
- **MINOR — sealed-column path deviation (cycle 3/7):** the plan expected a pure beeline
  sequence `[5,1],[6,1]`; the plan's own `NextStep` spec switches to gradient once a tile
  is reachable, so the actual path `[1,0]…[5,0],[6,0],[6,1],[6,2]` (wall traversal at
  [3,0]) is the correct consequence of the pinned spec. `SealedColumn_BeelineStepsWalkThroughWalls`
  pins the actual path with the same endpoint and tick math. Consistent, documented in
  impl-report deviation 3.
- **NIT — `Sim.Step` allocates `new GroundMovement()` every tick** (`src/Bloomfall.Sim/Core/Sim.cs`,
  movement phase). The archetype is a stateless sealed class; a readonly field would avoid
  the per-tick allocation. No correctness/determinism impact; left unfixed (out of M0 scope churn).
- **NIT — `FlowField.NextStep` at `from == goal`** (delta 0,0): `|dx| >= |dy|` → steps +X.
  Unreachable in `Sim` because enemies on the Heartwood tile are consumed in the leak phase
  each tick (and speed 3.0 cannot cross two tiles in one tick). Documented behavior, no action.
- **NIT — `data/` changed** (`data/enemies.json`, `data/waves/heartwood.json`): per repo rules,
  `tools/SyncData` must run before any Godot export build. `src/Bloomfall.Game/res/data` is
  not tracked in the repo yet, so there is nothing to sync at this stage; noted for M0-003/export.

TDD evidence is sound: red observed in cycles 1, 2, 5, 6 (including the cycle-6
`spawn_interval_ticks` dues bug caught by its own pinned red test); cycles 3/7/8 went
straight green against existing implementations, which the impl-report records honestly
as deviations. Tests assert behavior with pinned tick-exact math (20 ticks/tile, spawns at
1/30/…/150, leaks at 160/…/309, Sap 100 → 88), not implementation details.

Boundary/convention review:
- `Bloomfall.Sim` stays net8.0 with zero Godot references (ArchitectureTests guard green).
- No RNG at all — spawn schedule and gradient/beeline are fully deterministic; no
  transcendentals (int axis signs only). `SameSeed_IdenticalMarchState` green.
- `RunState` gains `SapLevel` (int, default 100) + `List<Enemy>`; JSON round-trip extended
  and green (`Vec2i` via positional record-struct ctor, no converters). Immutable `Heartwood`
  record not mutated; live value lives in `RunState` per the story-plan risk pin.
- All game numbers live in `data/` JSON (cinderling hp 20 / leak_damage 2 trace to GDD §10;
  speed 3.0 and the 30-tick interval are flagged M0 tuning via `$comment_m0_tuning`).
  Top-level `enemies`/`waves` keys kept; waves 2–11 and other roster entries untouched.
- `Run(int seed)` signature preserved for `Boot.cs` / existing `SimTests`; loader exceptions
  wrapped into the `MapLoadException` contract (knowledge nit 4 from M0-001 addressed).
- `Run.FindRepoRoot` walk-up works for `dotnet test`; the Godot-export path-resolution risk
  is documented in the plan and deferred to M0-003 (owns `res/data` via `tools/SyncData`).
- Scope held: no phase machine, no WaveDirector, no combat, no Godot view changes
  (`Bloomfall.Game` untouched; the dirty `project.godot` editor-config change is unrelated
  and was deliberately excluded from all commits).

## Verification

- `dotnet build BLOOMFALL.sln` — succeeded, 0 warnings, 0 errors (re-run by reviewer).
- `dotnet test tests/Bloomfall.Sim.Tests` — **53/53 passed**, 0 failed, 0 skipped
  (re-run by reviewer; matches implementer report).
- ArchitectureTests guards (zero-Godot Sim, no unseeded `Random`, no transcendentals, data
  top-level keys) green; pre-existing suites (`MapGridLoaderTests`, `RngTests`, `SimTests`
  incl. `SameSeed_Advance_IdenticalState`) green.
- CI: `gh pr checks` run once after PR creation — no checks reported on the branch
  (best-effort; not blocking).

## Commit

- Story code/artifact commits on `sdlc/M0-002-flow-field-enemy-march`: `b1fd281` (docs
  artifacts) through `6264cec` (cycle 8), plus `55699e2` (docs: impl report + story state).
- This review commit: `34d0f83` (docs: review approved, story state → done, PR #2).
- Excluded as unrelated: `src/Bloomfall.Game/project.godot` (editor config, left dirty per
  orchestrator instruction).

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/2

## Escalation

None — approved.