# Implementation Plan: M0-002-flow-field-enemy-march

Gate: SDLC step 3 (TDD implementation plan). Inputs: `story.md`, `story-plan.md` (10 ACs),
`story-evaluation.md` (APPROVED; implementer notes 1–7 honored below), ARCHITECTURE §2/§3.1/§3.3/§3.4/§5/§8/§3.14,
BLOOMFALL_GDD §10 + Appendix B, CONSISTENCY_AUDIT ledger, knowledge `2026-12-m0-001-data-driven-map-load.md`.

Current state verified against code: `FlowField.Recompute()` and `Sim.Step()` are empty stubs;
no `Enemy`, no `SpawnQueue`, no `MovementArchetypes`; `RunState` has no `SapLevel`/enemies;
`Run(seed)` builds `new SimCore(seed)` → default empty `MapGrid` (Heartwood == null);
`Boot.cs` and `SimTests` call `new Run(seed:)` — that signature must keep working.
`FlowField` currently has zero call sites, so changing its constructor is safe.

## Pinned conventions (read before any cycle)

- **Tick base:** `TickClock.Tick` is 1-based after the first step (`Advance(1f/60f)` → `Tick == 1`;
  `Consume` increments `Tick` before returning steps). Tests drive ticks with a helper
  `AdvanceTicks(sim, n)` = `for i < n: sim.Advance(TickClock.Dt)` — float-exact (accumulator
  cancels to exactly 0 each call), avoiding boundary drift in long marches.
- **Spawn schedule (evaluator note 2):** wave-1 due ticks are 0-indexed: **0, 30, 60, 90, 120, 150**
  (6 entries × 30-tick interval, due = i × spawn_interval_ticks). `SpawnQueue.ReleaseDue(tick)`
  releases entries with `DueTick <= tick`. Observed spawn ticks: first spawn on the first step
  (tick 1), all 6 spawned by tick 150; wave 1 is the only wave with composition in M0, so
  spawning never resumes after tick 150.
- **Step order (pinned):** per tick: (1) if `Phase == Defeat` → return (terminal for M0);
  (2) spawn queue releases due entries → enemies created at the vent tile with `Progress = 0`;
  (3) movement: every enemy advances; (4) leak resolution: enemy with `Tile == Heartwood.Tile`
  deals `LeakDamage` to `State.SapLevel` (clamped at 0) and is removed; (5) if
  `SapLevel <= 0` → `Phase = RunPhase.Defeat`. `Step` runs unconditionally in Scouting (M0;
  the full phase machine is M3-001).
- **Movement math:** per tick `Progress += SpeedTilesPerSec * TickClock.Dt` (float).
  Cinderling 3.0 tiles/sec × 1/60 = 0.050000004 tiles/tick → **20 ticks per tile**
  (19 × 0.050000004 = 0.95 < 1; 20 × … = 1.00000008 ≥ 1). Move loop:
  `while (Progress >= 1.0f) { Progress -= 1.0f; Tile = NextTile(...); }`.
- **March timing:** an enemy spawned on tick S moves on tick S (spawn precedes movement in the
  step order). vent_north [12,0] → Heartwood [12,8] = 8 tiles = 160 movement steps → leaks on
  tick **S + 159**. Wave 1: first Cinderling spawns tick 1, leaks tick 160; last spawns tick
  150, leaks tick 309. Total wave-1 leak damage = 6 × 2 = **12** (Sap Level 100 → 88).
- **Gradient step (Ground archetype):** from the enemy's tile, scan `Vec2i.Orthogonals` in
  order (+X, −X, +Y, −Y); candidates = in-grid, unblocked, finite-distance neighbors; pick the
  lowest `Distance`, ties → first in `Orthogonals` order. If the current tile is unreachable
  (sentinel distance) or no neighbor has finite distance → **beeline**: Manhattan step toward
  `Heartwood.Tile` — move along the axis with the larger remaining |delta|, tie → X first;
  blocked tiles are walked through. No `sqrt`, no transcendentals (axis signs only).
- **Unreachable sentinel:** `FlowField.Distance` returns `int.MaxValue` for blocked/out-of-grid/
  unreachable tiles. `Heartwood.Distance == 0` by definition.
- **Sap Level ownership (story-plan risk):** `Heartwood` record stays immutable (starting value
  only). The live mutable value is `RunState.SapLevel` (int), initialized in the `Sim`
  constructor from `Grid.Heartwood?.SapLevel`. On the empty default map (Heartwood == null) it
  keeps the `RunState` default — pinned to **100** (evaluator note 3: sane, serializable).
- **Heartwood == null no-op:** no spawns (`Spawns` is null unless wired), no enemies, no leaks —
  keeps existing `SimTests` (`Advance_StepsExactlyAt60Hz`, `SameSeed_*`) green.

## Criterion → test map

| AC (story-plan.md) | Test(s) |
|---|---|
| 1. FlowField BFS + golden distances + recompute on `Blocked` change | `FlowFieldTests.BFS_Distances_ExactOnGoldenGrid`, `FlowFieldTests.BlockedTile_Unreachable_AndNeighborsReroute` |
| 2. Sealed-lane beeline, never freeze | `FlowFieldTests.SealedColumn_BeelineStepsWalkThroughWalls`, `FlowFieldTests.Gradient_Step_TieBreakXBeforeY` (incl. reachable-adjacent-to-seal case, evaluator note 5), `EnemyMarchTests.SealedNorthLane_EnemiesBeelineAndStillLeak` |
| 3. Enemy entity + Ground archetype (+ Flying/Burrower/Boss stubs) | `EnemyMarchTests.GroundMovement_FollowsGradient_AndAccumulatesTwentyTicksPerTile`, `FlowFieldTests.Gradient_Step_TieBreakXBeforeY` |
| 4. Cinderling spawn from North vent, 30-tick schedule | `EnemyMarchTests.SpawnQueue_ReleasesOnPinnedDueTicks`, `EnemyMarchTests.Wave1_SpawnsSixCinderlingsOnPinnedSchedule` |
| 5. Leak rule (2 dmg, enemy consumed) | `EnemyMarchTests.UndefendedMarch_LeaksTwoSapPerCinderling` |
| 6. Defeat at 0, stepping stops | `EnemyMarchTests.Defeat_AtZeroSapLevel_StopsStepping` (evaluator note 1: low seeded SapLevel) |
| 7. `Sim.Step` wired at fixed 60 Hz, tick-exact | `EnemyMarchTests.Wave1_SpawnsSixCinderlingsOnPinnedSchedule` + `UndefendedMarch_LeaksTwoSapPerCinderling` (tick-exact); pre-existing `SimTests.Advance_StepsExactlyAt60Hz` stays green |
| 8. Data traceability (enemies.json / waves json, top-level keys kept) | `EnemyMarchTests.CinderlingStats_AndWave1Data_Shape` + existing `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape` |
| 9. RunState serializable (SapLevel + enemies) | extended `SimTests.RunState_SerializesAndRoundTrips` |
| 10. Boundaries green (zero Godot, no Random, no transcendentals) | full `dotnet test tests/Bloomfall.Sim.Tests` + `dotnet build BLOOMFALL.sln` (ArchitectureTests guards) |

## TDD cycles

- [ ] Cycle 1: FlowField BFS on open grid (golden distances)
- [ ] Cycle 2: Blocked-tile recompute (unreachable sentinel + reroute)
- [ ] Cycle 3: Gradient step tie-break + sealed-lane beeline
- [ ] Cycle 4: Enemy entity + Ground archetype + SpawnQueue (unit level)
- [ ] Cycle 5: RunState.SapLevel/Enemies + Sim.Step wiring (spawn → move → leak → defeat)
- [ ] Cycle 6: Run.cs data wiring (map + enemies.json + waves/heartwood.json)
- [ ] Cycle 7: Sealed-lane beeline integration on the golden map
- [ ] Cycle 8: Determinism + RunState round-trip extension
- [ ] Cycle 9: Boundary hardening — full build + suite green

### Cycle 1: FlowField BFS on open grid (golden distances)

- Failing test: new `tests/Bloomfall.Sim.Tests/FlowFieldTests.cs`,
  `BFS_Distances_ExactOnGoldenGrid` — load `data/maps/heartwood.json` via `MapGridLoader.Load`
  (reuse the `RepoRoot()` walk-up-from-`AppContext.BaseDirectory` helper pattern from
  `MapGridLoaderTests`), `new FlowField(grid)` + `Recompute()`, assert:
  `Distance([12,8]) == 0` (Heartwood), `Distance([12,0]) == 8` (vent_north),
  `Distance([23,8]) == 11` (vent_east), spot checks `Distance([12,4]) == 4`,
  `Distance([0,0]) == 20`, `Distance([23,0]) == 19`.
- Minimal implementation: `src/Bloomfall.Sim/Pathing/FlowField.cs` — constructor
  `FlowField(MapGrid grid)` (no call sites exist yet, so the API change is free);
  `int Distance(Vec2i tile)` (sentinel `int.MaxValue` for out-of-grid/blocked/unreachable);
  `bool IsReachable(Vec2i)`; `Recompute()` = multi-source-free BFS from `grid.Heartwood.Tile`
  over in-grid unblocked tiles using `Vec2i.Orthogonals` (queue of `Vec2i`, distance array
  `int[width, height]`). No-op when `Heartwood == null` (all distances sentinel).
  Wire in `src/Bloomfall.Sim/Core/Sim.cs`: add `public FlowField Field { get; }` constructed
  with `Grid`; call `Field.Recompute()` in the ctor only when `Grid.Heartwood is not null`.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FlowFieldTests` → red
  (`Recompute` empty, distances all sentinel) → green; full suite still green (FlowField has
  no other consumers).

### Cycle 2: Blocked-tile recompute (unreachable sentinel + reroute)

- Failing test: `FlowFieldTests.BlockedTile_Unreachable_AndNeighborsReroute` — hand-built
  open 5×5 `MapGrid` (full ctor, Heartwood at [2,2], no vents/lanes/lattice): before blocking,
  `Distance([2,0]) == 2`; then set `Blocked[2,1] = true` and `Blocked[2,3] = true`, call
  `Recompute()` again, assert `Distance([2,1]) == int.MaxValue`, `Distance([2,0]) == 4`
  (reroute via [1,0]→[1,1]→[1,2]), `Distance([2,2]) == 0` unchanged. This is the manual
  recompute trigger pinned by the story-plan (no grow/prune API in M0).
- Minimal implementation: `FlowField.Recompute()` reads the current `Grid.Blocked` each call
  (BFS skips blocked tiles; blocked tiles get sentinel distance). Nothing else changes.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FlowFieldTests` → red (stale field /
  blocked tiles not excluded) → green; full suite green.

### Cycle 3: Gradient step tie-break + sealed-lane beeline

- Failing tests (all in `FlowFieldTests.cs`):
  - `Gradient_Step_TieBreakXBeforeY` — hand-built 3×3 grid, Heartwood [1,1]: from [0,0] both
    orthogonal neighbors [1,0] and [0,1] have distance 1 → `NextStep([0,0]) == new Vec2i(1,0)`
    (`Orthogonals` order: +X first). Also assert the reachable-adjacent-to-seal case (evaluator
    note 5): on the 5×5 grid with [2,1]/[2,3] blocked, `NextStep([1,1])` picks the unblocked
    lowest-distance neighbor ([2,1] excluded) and never freezes.
  - `SealedColumn_BeelineStepsWalkThroughWalls` — hand-built 7×5 grid, Heartwood [6,2]; block
    column x=3 fully (y 0–4) → tiles with x < 3 unreachable (sentinel). Assert `NextStep` from
    [0,0] (unreachable) beelines: [1,0], [2,0], [3,0] (through the wall), [4,0], [5,0]
    (dx=dy=2 tie → X first), [5,1] (dy larger), [6,1] (tie → X first), [6,2] — 8 steps =
    Manhattan distance, axis rule: larger remaining |delta| first, X before Y on ties.
- Minimal implementation: `FlowField.NextStep(Vec2i from, Vec2i goal)` — pinned to return the
  **next tile in absolute coordinates** (not a delta; Cycle 7's sealed-column loop iterates
  `NextStep(current)`). If `IsReachable(from)`: scan `Vec2i.Orthogonals`, candidates in-grid +
  unblocked + finite distance, pick min distance (ties → array order); else Manhattan step toward
  `goal`: `dx = goal.X - from.X`, `dy = goal.Y - from.Y`; if `|dx| >= |dy|` step `(sign(dx), 0)`
  else `(0, sign(dy))` (X wins ties by the `>=`). Pure int math, no sqrt.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FlowFieldTests` → red (no `NextStep`)
  → green; full suite green.

### Cycle 4: Enemy entity + Ground archetype + SpawnQueue (unit level)

- Failing tests: new `tests/Bloomfall.Sim.Tests/EnemyMarchTests.cs`:
  - `SpawnQueue_ReleasesOnPinnedDueTicks` — construct `SpawnQueue(ventTile: [12,0], entries:
    due ticks 0, 30)`; `ReleaseDue(0)` → 1 entry (due 0 released on tick 1 per the pinned
    convention `DueTick <= tick`), `ReleaseDue(29)` → 0, `ReleaseDue(30)` → 1, `ReleaseDue(31)`
    → 0 (each entry releases exactly once).
  - `GroundMovement_FollowsGradient_AndAccumulatesTwentyTicksPerTile` — hand-built grid +
    Heartwood, enemy (speed 3.0) at vent tile: apply the movement step formula
    (`Progress += 3.0f * TickClock.Dt`; `while Progress >= 1.0f` tile step) 19 times → tile
    unchanged; 20th time → advanced exactly 1 tile toward the Heartwood (gradient step).
- Minimal implementation:
  - `src/Bloomfall.Sim/Entities/Enemy.cs` — plain serializable class, public get/set:
    `int Id`, `string TypeId`, `int Hp`, `int LeakDamage`, `float SpeedTilesPerSec`,
    `Vec2i Tile`, `float Progress` (evaluator note 4: no custom converter needed; `Vec2i`
    record struct round-trips via its positional constructor).
  - `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs` — `public interface IMovementArchetype
    { Vec2i NextTile(Enemy enemy, FlowField field, Vec2i goal); }`; `public sealed class
    GroundMovement : IMovementArchetype` delegating to `field.NextStep` (gradient, beeline
    fallback); stubs `FlyingMovement` / `BurrowerMovement` / `BossMovement` implementing the
    interface with `throw new NotSupportedException("M3-004 / M6-001")` (never called in M0).
  - `src/Bloomfall.Sim/Waves/SpawnQueue.cs` — `public sealed class SpawnQueue` holding
    `Vec2i VentTile` + pending entries `(string EnemyId, int DueTick)`;
    `List<SpawnEntry> ReleaseDue(long tick)` pops entries with `DueTick <= tick` once each.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter EnemyMarchTests` → red (types missing)
  → green; full suite green.

### Cycle 5: RunState.SapLevel/Enemies + Sim.Step wiring (spawn → move → leak → defeat)

- Failing tests (`EnemyMarchTests.cs`), driving `Sim` directly with the golden map
  (`MapGridLoader.Load(goldenPath)`), a hand-built wave-1 `SpawnQueue` (6 × cinderling,
  due 0/30/…/150, vent tile [12,0]), and inline Cinderling stats (hp 20, leak 2, speed 3.0 —
  replaced by real data in Cycle 6):
  - `UndefendedMarch_LeaksTwoSapPerCinderling` — `AdvanceTicks(sim, 160)` → tick 160: exactly
    1 leak → `State.SapLevel == 98`, enemy count 5 (6 spawned by tick 150, 1 consumed).
    `AdvanceTicks(sim, 149)` → tick 309: all leaked → `SapLevel == 88`, enemy count 0.
  - `Defeat_AtZeroSapLevel_StopsStepping` (evaluator note 1) — set
    `sim.State.SapLevel = 4` before advancing (wave 1 max damage is 12 < 100, so 100 cannot
    reach 0): leaks at tick 160 (4 → 2) and tick 189 (2 → 0 → `Phase == RunPhase.Defeat`).
    Record remaining enemy positions, `AdvanceTicks(sim, 60)` more → phase still Defeat,
    `SapLevel == 0`, enemy count and positions frozen (Step returns early), no further leaks.
- Minimal implementation:
  - `src/Bloomfall.Sim/Core/RunState.cs` — add `public int SapLevel { get; set; } = 100;`
    (pinned default, evaluator note 3) and `public List<Enemy> Enemies { get; set; } = new();`.
  - `src/Bloomfall.Sim/Core/Sim.cs` — ctor: `State.SapLevel = Grid.Heartwood?.SapLevel ??
    State.SapLevel`; add `public SpawnQueue? Spawns { get; set; }` and an enemy-stats
    dictionary `IReadOnlyDictionary<string, EnemyStats>` (Run sets it; Cycle 5 test sets it
    inline) where `EnemyStats` is a small record `(int Hp, int LeakDamage, float
    SpeedTilesPerSec)` in `Entities/Enemy.cs`. `Step()` implements the pinned step order:
    Defeat early-return → `Spawns?.ReleaseDue(Tick)` creates `Enemy` at `Spawns.VentTile`
    (sequential `Id`, stats from the dictionary) → for each enemy:
    `Progress += SpeedTilesPerSec * TickClock.Dt; while (Progress >= 1.0f) { Progress -= 1.0f;
    Tile = new GroundMovement().NextTile(enemy, Field, heartwood.Tile); }` → leak resolution
    (`Tile == Heartwood.Tile` → `SapLevel = Max(0, SapLevel - LeakDamage)`, remove) →
    `if (SapLevel <= 0) State.Phase = RunPhase.Defeat`. Heartwood == null → everything no-ops.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter EnemyMarchTests` → red → green;
  full suite green (default-map `SimTests` unaffected: no spawns, no Heartwood).

### Cycle 6: Run.cs data wiring (map + enemies.json + waves/heartwood.json)

- Failing tests (`EnemyMarchTests.cs`), driving `new Run(seed: 1234)` (signature unchanged for
  `Boot.cs` / existing `SimTests`):
  - `Wave1_SpawnsSixCinderlingsOnPinnedSchedule` — `AdvanceTicks(run.Sim, 1)` → exactly 1
    enemy, `TypeId == "cinderling"`, `Hp == 20`, `LeakDamage == 2`, `SpeedTilesPerSec == 3.0f`,
    `Tile == [12,0]` (vent_north); `AdvanceTicks(run.Sim, 29)` → tick 30 → 2 enemies;
    `AdvanceTicks(run.Sim, 120)` → tick 150 → 6 enemies; `AdvanceTicks(run.Sim, 30)` → tick
    180 → still 6 spawned minus leaks (tick 160 leaked 1 → 5 on the field, 1 consumed; assert
    total spawned == 6 by tracking count + leaks: count 5, `SapLevel == 98`).
  - `CinderlingStats_AndWave1Data_Shape` — parse `data/enemies.json` and
    `data/waves/heartwood.json` directly: cinderling entry has `hp: 20`, `leak_damage: 2`,
    `speed_tiles_per_sec: 3.0`; wave 1 has `vent: "vent_north"`, `spawn_interval_ticks: 30`,
    `composition: [{ enemy: "cinderling", count: 6 }]`; top-level `enemies` / `waves` keys kept.
- Minimal implementation:
  - `data/enemies.json` — cinderling entry gains `"hp": 20, "leak_damage": 2,
    "speed_tiles_per_sec": 3.0, "movement": "ground"`; add a `$comment_m0_tuning` noting
    3.0 tiles/sec pins GDD §10 "Fast" as an M0 tuning target. Keep the top-level `enemies`
    key and all other entries untouched.
  - `data/waves/heartwood.json` — wave 1 object gains `"vent": "vent_north",
    "spawn_interval_ticks": 30, "composition": [{ "enemy": "cinderling", "count": 6 }]`;
    waves 2–11 untouched; keep top-level `waves` key and `vents_by_wave` (stays `{}`; M3).
  - `src/Bloomfall.Sim/Run.cs` — keep `Run(int seed)`; resolve repo root by walking up from
    `AppContext.BaseDirectory` for `BLOOMFALL.sln` (same pattern as the test helpers); load
    `data/maps/heartwood.json` via `MapGridLoader.Load` and wrap `FileNotFoundException` /
    `KeyNotFoundException` into `MapLoadException(path, field, ruleId)` (evaluator note 7);
    pass the grid to `Sim`; parse `data/enemies.json` into the stats dictionary (fail fast on
    missing cinderling fields); parse `data/waves/heartwood.json` wave 1 → `SpawnQueue`
    (due ticks = i × spawn_interval_ticks; vent id looked up in `grid.Vents`, unknown id →
    `MapLoadException(_, "vent", "vent_id_unknown")`); wire `sim.Spawns` and the stats dict.
- Data changes: `data/enemies.json`, `data/waves/heartwood.json` (above).
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter EnemyMarchTests` → red → green;
  full suite green — especially `SimTests.SameSeed_Advance_IdenticalState` (asserts only
  Tick/Phase/Wave/Sap/Compost/Fertility, all unchanged by the march) and
  `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape` (keys kept).

### Cycle 7: Sealed-lane beeline integration on the golden map

- Seal geometry (evaluator revision 1, option a): on the golden 24×16 map, block
  `Blocked[x,y] = true` for **x ∈ {11, 12, 13}, y ∈ 0–7** (3 columns × 8 rows = 24 tiles).
  A single-column seal of x=12 alone does NOT isolate vent_north [12,0]: columns x=11 and x=13
  stay open, so BFS reaches [12,0] at distance **10** (neighbors [11,0]/[13,0] at distance 9,
  tie → +X → down column 13 to [13,8] at distance 1, then Heartwood) and enemies follow the
  gradient (10 tiles = 200 ticks; first leak tick 200, all leaked by tick 349). The 3-column
  seal makes every orthogonal neighbor of [12,0] ([11,0], [13,0], [12,1]) blocked → sentinel →
  true beeline, preserving the 160/309/88 pin.
- Failing test: `EnemyMarchTests.SealedNorthLane_EnemiesBeelineAndStillLeak` — `new Run(seed:)`
  (golden map loaded), apply the seal above, call `run.Sim.Field.Recompute()` (manual trigger,
  pinned), assert `run.Sim.Field.Distance([12,0]) == int.MaxValue` (truly unreachable), then:
  - `AdvanceTicks(run.Sim, 160)` → tick 160: first leak (spawn tick 1 + 8 tiles × 20 ticks/tile
    = 160 movement ticks) → `SapLevel == 98`, enemy count 5 (6 spawned by tick 150, 1 consumed).
    Enemies beeline straight down column 12 (dy=8 > dx=0 at every step; `|dx| >= |dy|` is false
    → Y step), walking through the sealed tiles [12,1]–[12,7] to Heartwood [12,8].
  - `AdvanceTicks(run.Sim, 149)` more → tick 309 (last spawn tick 150 + 159): all 6 leaked →
    `SapLevel == 88`, enemy count 0.
- Minimal implementation: none expected beyond Cycles 3–6 (beeline already in `NextStep`;
  `Field` is public on `Sim`). If the beeline walks the sealed tiles incorrectly, fix in
  `FlowField.NextStep` only.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter EnemyMarchTests` → red → green;
  full suite green.

### Cycle 8: Determinism + RunState round-trip extension

- Failing tests:
  - `EnemyMarchTests.SameSeed_IdenticalMarchState` — two `new Run(seed: 12345)`; advance both
    with the same split sequence (`Advance(0.3f)` then `Advance(0.4f)` etc. — identical call
    pattern only) for 200 ticks total; assert identical `Tick`, `Phase`, `SapLevel`, enemy
    count, and per-enemy `Tile`/`Progress`/`Hp`/`LeakDamage` (order-insensitive compare by Id).
    No RNG is involved — movement and spawns are fully deterministic (ARCHITECTURE §3.14).
  - Extend `SimTests.RunState_SerializesAndRoundTrips` — add `SapLevel = 88` and a list with
    one `Enemy { Id = 1, TypeId = "cinderling", Hp = 20, LeakDamage = 2,
    SpeedTilesPerSec = 3.0f, Tile = new Vec2i(12, 3), Progress = 0.35f }`; serialize →
    deserialize → assert every field round-trips (no custom converters; `Vec2i` record struct
    round-trips via its positional constructor — evaluator note 4).
- Minimal implementation: test-only, plus any `Enemy`/`RunState` property-visibility fixes
  needed for plain `System.Text.Json` round-trip.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests` → red → green; full suite green.

### Cycle 9: Boundary hardening — full build + suite green

- No new tests. Re-run the complete verification: `dotnet build BLOOMFALL.sln` and
  `dotnet test tests/Bloomfall.Sim.Tests`. Confirm:
  - `ArchitectureTests.SimProject_HasZeroGodotReferences` (net8.0 csproj untouched),
    `SimSource_UsesNoUnseededSystemRandom` (this story uses no RNG at all),
    `SimSource_UsesNoTranscendentals` (movement is `+ − × ÷` + int axis signs only),
    `DataFiles_ParseAndKeepExpectedShape` (top-level `enemies` / `waves` keys kept).
  - Pre-existing suites green: `MapGridLoaderTests`, `RngTests`, `SimTests`.
- Fix-forward any drift; no scope additions.

## Branch

`sdlc/M0-002-flow-field-enemy-march` (cut from `main` at `ecf8c59`; depends-on M0-001 is
merged at `ccedb42` / PR #1 — no ordering conflict). Commits per cycle using the
`sdlc-commit` helper skill; conventional-commit style matching repo history
(`feat(sim): ...`).

## Out of scope for this task

- Phase state machine beyond the Defeat transition; Scouting/Tending/Victory logic (M3-001).
- Full WaveDirector, per-wave scheduling beyond wave 1, `vents_by_wave` population, season
  logic, wave `sap_reward` application to the Sap wallet (M3-002; wave-1 reward stays
  data-only — the `$comment_rewards` interpolation nit is pre-existing and explicitly not
  fixed here, evaluator note 6).
- Branch grow/prune and Maw placement APIs — tests mutate `Blocked` and call `Recompute()`
  manually; automatic invalidation-on-mutation lands with the growth stories.
- Enemy combat (HP loss from organisms), corpse piles, other enemy types, Flying/Burrower/Boss
  behavior (M1-003, M3-004).
- Godot rendering of the march (M0-003); `Bloomfall.Game` is untouched.
- `MapGridLoader` changes (done in M0-001) and docs changes.

## Risks / fallbacks

- **Float accumulation over long marches:** 3.0 × 1/60 = 0.050000004 tiles/tick; 20 ticks per
  tile is float-exact, but tests must use the `AdvanceTicks` helper (single `Advance(n * Dt)`
  can sit on an accumulator boundary). Fallback: if a tick-exact assertion flakes, pin the
  helper as the only sanctioned driving pattern and keep `Advance` for real-time use.
- **`Run` repo-root resolution at runtime:** walking up from `AppContext.BaseDirectory` works
  for `dotnet test` but may miss when the sim is hosted elsewhere (Godot export copies data to
  `res/data`). Fallback: keep the walk-up + `MapLoadException` wrapping (evaluator note 7);
  M0-003 owns the Godot-side path (`tools/SyncData` → `res/data`) if needed.
- **Sap Level default on the empty map (evaluator note 3):** pinned to 100 on `RunState` so
  the round-trip test and default-map `Sim` stay sane; march no-ops anyway when
  `Heartwood == null`. Do not mutate the immutable `Heartwood` record.
- **Gradient edge case (evaluator note 5):** a reachable enemy always has a finite-distance
  neighbor along its BFS path, so gradient-following can't freeze; beeline covers only
  unreachable-tile enemies. Covered explicitly in `Gradient_Step_TieBreakXBeforeY`.
- **`SpawnQueue` release semantics:** due ticks are 0-indexed (evaluator note 2); a `DueTick <=
  tick` comparison against the 1-based `TickClock.Tick` releases the first entry on tick 1.
  If implementation drifts to 1-indexed dues, the tick-exact spawn test catches it.
- **Data schema growth:** only additive fields on existing entries; top-level keys and all
  other enemies/waves untouched, so `ArchitectureTests` and `MapGridLoaderTests` (golden map
  untouched) stay green.
- **Speed/interval are invented M0 tuning values** (GDD §10 says only "Fast"): flagged in
  `data/enemies.json` `$comment_m0_tuning` and `data/waves/heartwood.json`; balance passes may
  retune without code changes.
