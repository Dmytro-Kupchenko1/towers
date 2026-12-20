# Implementation Plan Evaluation: M0-003-godot-grid-view

## Verdict: APPROVED

Evaluated against: `impl-plan.md`, `story-plan.md`, `story-evaluation.md` (APPROVED),
`story.md`, knowledge notes m0-001/m0-002, and the actual source: `Run.cs`, `Sim.cs`,
`TickClock.cs`, `RunState.cs`, `Enemy.cs`, `FlowField.cs`, `MapGrid.cs`, `Vec2i.cs`,
`MapLoadException.cs`, `Scenes/Boot.cs`, `Scenes/Boot.tscn`, `Bloomfall.Game.csproj`,
`Bloomfall.Sim.Tests.csproj`, `ArchitectureTests.cs`, `EnemyMarchTests.cs`,
`BLOOMFALL.sln`, `data/maps/heartwood.json`, `data/enemies.json`,
`data/waves/heartwood.json`, `tools/SyncData/Program.cs`.

## Checklist results

1. **Coverage — PASS.** All 9 ACs map to cycles: AC1→Cycle 6 (`GridFeatureLayoutTests`,
   geometry derived from `MapGridLoader.Load`, 15 lane tiles verified against
   heartwood.json), AC2→Cycles 3+5 (`ViewPoolTests` + `ViewCount_MatchesEnemyCount_AtPinnedTicks`),
   AC3→Cycle 2 (`ViewMathTests` pins (800, 129.6) px / clamp (800, 160)) + Cycle 5
   `RenderPositions_MatchViewMath` cross-check, AC4→Cycle 7 (`HudLabelTests` Sap 100→98,
   Wave honest 0), AC5→Cycle 4 (`RunDataRootTests`) + Cycle 7 Boot `res://res/data` wiring,
   AC6→Cycle 5 `RunStateSnapshot_ByteIdenticalAroundSyncs` (+ Cycle 1 viability smoke),
   AC7→no `data/` changes, 64 px only new constant, sim-driven tests, AC8→Cycle 8 final gate,
   AC9→honestly deferred with the `.pck` caveat flagged for step 6.

2. **TDD ordering — PASS.** Every cycle states the failing test before the minimal
   implementation with an explicit red→green verify; Cycle 4 runs the full Sim.Tests suite
   (ArchitectureTests + EnemyMarchTests stay green); Cycle 5 runs both suites. Cycle 8 is an
   explicitly-declared integration gate with no new test — acceptable as the final step, not
   a feature cycle.

3. **Realism — PASS.** All referenced files exist with the claimed contents (verified:
   Run.cs lines 45/67 raw `FileNotFoundException`, three `Path.Combine(root, "data", …)`
   sites, `FindRepoRoot`; `Sim.State/Grid/Field/Alpha`; `RunState.SapLevel=100/Wave=0/Enemies`;
   `Enemy.Id/Tile/Progress/SpeedTilesPerSec`; `TickClock.Dt=1f/60`; `NextStep(from, goal)`;
   `Vec2i` operators; `MapGrid.Width/Height/Vents/RootNodes/Heartwood/Lanes`; Boot.tscn
   minimal; sln lacks Game.Tests → Cycle 1 adds it). New files are clearly marked new.
   Commands are the skill's two exactly, plus `dotnet test tests/Bloomfall.Game.Tests` —
   the story-plan-mandated new net10.0 xunit project, dotnet-runnable with no editor, so
   honest under the no-Godot-editor constraint.

4. **Boundaries — PASS.** The only sim change is `Run.cs`'s `dataRoot` string parameter —
   no Godot API, no RNG, no transcendentals (`Math.Clamp` is allowed per the
   ArchitectureTests guard comment and isn't in the forbidden regex; `ViewMath` lives in
   `Bloomfall.Game` anyway). Game numbers unchanged: no `data/` edits; 64 px is a
   presentation constant in the view; HUD values read from sim state at runtime. View
   systems are Boot-wired per ARCHITECTURE §2 / the approved story-plan touchpoints.

5. **Determinism — PASS.** No RNG and no sim ticks added; interpolation is a pure read of
   `Progress`/`Alpha`/`SpeedTilesPerSec`/`NextStep`; `RunState` stays serializable (proven
   by the byte-identical snapshot test and M0-002 knowledge note 3). Tick pins match
   M0-002 knowledge note 1 exactly (spawns 1/30/…/150, first leak 160, all leaked 309,
   Sap 100→88; view counts 1→1, 30→2, 150→6, 160→5 active+1 pooled, 309→0+6,
   `TotalCreated == 6` — internally consistent: 160−1 = 309−150 = 159 ticks/march).

6. **Size — PASS.** One coherent M0-sized change on `sdlc/M0-003-godot-grid-view`: view
   layer (ViewMath/ViewPool/ViewSync/EnemyView/GridRenderer/Hud) + Boot wiring + Camera2D +
   the single `Run.cs` dataRoot overload + one new test project + sln entry. Committable as
   one PR; uncommitted `project.godot` tweak and modified `PROGRESS/` files explicitly left
   alone.

## Notes for implementer

- **Both evaluator notes are reflected in the plan** (Risk 3 = per-file exception nuance,
  Risk 4 = `.pck` caveat; AC 9 deferral flagged for step 6 in Cycle 8). Cycle 4's tests
  assert the actual per-file behavior (raw `FileNotFoundException` for missing
  `enemies.json`/`waves/heartwood.json`, `MapLoadException map_file_missing` for the map) —
  verified against Run.cs lines 30–33/45/67.
- **Tolerance nit (non-blocking):** Risk 5 calls ±0.01 px "at the floor" of the approved
  ±1e-4-tile contract, but ±0.01 px ≈ ±1.56e-4 tiles — about 1.56× looser than the contract
  floor (±1e-4 tiles = ±0.0064 px). Functionally irrelevant (float-exact error is ~1e-7 px
  and the pinned value (800, 129.6) is identical under either tolerance), but if you want
  literal contract adherence, assert in tile space at ±1e-4 tiles or tighten to ±0.0064 px.
- **Alpha ≈ 0 claim verified:** `AdvanceTicks` feeds exactly `TickClock.Dt` per tick, so the
  accumulator drains to exactly 0 and `Alpha = 0/Dt = 0` — Cycle 5's "Alpha ≈ 0 after
  integer-tick advances" note is correct.
- **Cycle 1 probe is the right first move:** record whether `new Godot.Node2D()` constructs
  under xunit; the pinned pure-core design (ViewMath/ViewPool/pure ViewSync/BuildLayout/
  HudLabels.Format) keeps every AC testable headless either way, with node attachment
  build-verified + deferred editor run.
- **`NextStep([12,1], [12,8]) = [12,2]` re-verified** (BFS distance 6 vs siblings 8;
  tie-order (+X, −X, +Y, −Y) irrelevant here — unique minimum).
- **SyncData (Cycle 8)** copies `data/` → `src/Bloomfall.Game/res/data` (verified), so
  `res://res/data` resolves correctly in editor runs after the sync; the repo-root fallback
  covers pre-sync editor runs. Run SyncData before any export build (M0-002 knowledge note 5).