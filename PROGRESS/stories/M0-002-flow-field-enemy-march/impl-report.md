# Impl Report — M0-002-flow-field-enemy-march

## Branch

`sdlc/M0-002-flow-field-enemy-march` (cut from `main` @ ecf8c59). 9 commits on the
branch (1 docs artifact commit + 8 cycle commits). Step 6 (review/commit/PR) has
not run — working tree holds only the unrelated `src/Bloomfall.Game/project.godot`
change, deliberately left uncommitted and excluded from every commit.

## Cycles executed (red → green per cycle)

| Cycle | Commit | Red observed | Green result |
|---|---|---|---|
| 1 — FlowField BFS (golden distances) | `49717a5` | CS0246/CS1061 on `FlowField(MapGrid)` API (compile-time red) | `BFS_Distances_ExactOnGoldenGrid`, `NoHeartwood_AllDistancesSentinel` green; suite 39 |
| 2 — Gradient step tie-break + blocked-aware recompute | `e45ae6b` | CS1061 on `NextStep`/`Recompute`; `Recompute_ReflectsBlockedChanges` failed (expected `MaxValue`, got 8) before the blocked-skip BFS fix | `GradientStep_Tie_BreaksToOrthogonalsArrayOrder`, `NextStep_FollowsGradient_ToHeartwood`, `Recompute_ReflectsBlockedChanges` green; suite 42 |
| 3 — Sealed-lane beeline (pinned tests) | `9469770` | Straight-green (implementation landed with cycle 2; see Deviations) | `BlockedTile_Unreachable_AndNeighborsReroute`, `Gradient_Step_TieBreakXBeforeY`, `SealedColumn_BeelineStepsWalkThroughWalls` green; suite 45 |
| 4 — Enemy + GroundMovement + SpawnQueue | `86094f0` | CS0246 on `SpawnQueue`/`SpawnEntry`/`Enemy`/`GroundMovement` | `SpawnQueue_ReleasesOnPinnedDueTicks`, `GroundMovement_FollowsGradient_AndAccumulatesTwentyTicksPerTile` green; suite 47 |
| 5 — RunState.SapLevel/Enemies + Sim.Step wiring | `970ad85` | CS1061 on `Sim.Spawns`/`Sim.EnemyStats`/`RunState.SapLevel` | `UndefendedMarch_LeaksTwoSapPerCinderling` (160 → Sap 98 / 5 enemies; 309 → Sap 88 / empty), `Defeat_AtZeroSapLevel_StopsStepping` (SapLevel 4 → 2 → 0 → Defeat, positions frozen) green; suite 49 |
| 6 — Run.cs data wiring | `445c412` | `Wave1_SpawnsSixCinderlingsOnPinnedSchedule` failed first run: 2 enemies at tick 1 — Run.cs read `spawn_interval_ticks` but never applied it (dues were 0,1,2,… instead of 0,30,…,150). Fixed to `i * interval`. | `Wave1_SpawnsSixCinderlingsOnPinnedSchedule` (spawns at ticks 1/30/…/150, first leak tick 160), `CinderlingStats_AndWave1Data_Shape` green; suite 51 |
| 7 — Sealed-column integration on golden map | `1e8759d` | Straight-green (blocked-aware BFS + beeline existed; see Deviations) | `SealedColumn_March_BeelinesDownColumnThroughWall`: `Distance([12,0]) == Unreachable`, first crossing lands on sealed tile [12,1] at tick 20, leak pins 160/309 → Sap 88; suite 52 |
| 8 — Determinism + round-trip extension | `6264cec` | Straight-green (SapLevel/Enemies serialization came with cycle 5; see Deviations) | `SameSeed_IdenticalMarchState` (two `Run(12345)`, 200 ticks, Tick/Phase/SapLevel/per-enemy state identical, order-insensitive by Id), `RunState_SerializesAndRoundTrips` extended with `SapLevel = 88` + one Enemy (Vec2i record struct round-trips via positional ctor, no converters); suite 53 |
| 9 — Boundary hardening | (no code change) | — | Full `dotnet build BLOOMFALL.sln` (0 errors) + full suite 53/53 green; `ArchitectureTests` guards (4) green: zero Godot refs in Sim, no unseeded Random, no transcendentals, data top-level keys intact |

## Files changed

- `src/Bloomfall.Sim/Pathing/FlowField.cs` — BFS `Recompute` (blocked-aware, skips `Blocked` neighbors), `Distance`/`IsReachable` (`Unreachable = int.MaxValue`), `NextStep` (gradient step; ties → Orthogonals order +X,−X,+Y,−Y; unreachable → beeline, larger |delta| axis first, X wins ties).
- `src/Bloomfall.Sim/Entities/Enemy.cs` — `Enemy` (Id, TypeId, Hp, LeakDamage, SpeedTilesPerSec, Tile, Progress) + `EnemyStats` record.
- `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs` — `IMovementArchetype`; `GroundMovement` delegates to `field.NextStep`; Flying/Burrower/Boss stubs throw `NotSupportedException` (M3-004 / M6-001).
- `src/Bloomfall.Sim/Waves/SpawnQueue.cs` — `SpawnEntry(EnemyId, DueTick)`; `ReleaseDue(tick)` releases `DueTick <= tick` entries exactly once (0-indexed dues → first release on tick 1).
- `src/Bloomfall.Sim/Core/RunState.cs` — `SapLevel = 100` default, `List<Enemy> Enemies`.
- `src/Bloomfall.Sim/Core/Sim.cs` — `Spawns`, `EnemyStats`, seeded-id counter; `Step()` order: Defeat check → spawn at vent (Progress 0) → move (`Progress += Speed × Dt`, `while (Progress >= 1.0f)` tile crossings via archetype) → leak (`Tile == Heartwood.Tile` → `SapLevel = Max(0, SapLevel − LeakDamage)`, consume) → `SapLevel <= 0` → Defeat. No Heartwood → all no-ops. `SapLevel` initialized from Heartwood data (golden: 100).
- `src/Bloomfall.Sim/Run.cs` — repo-root discovery (walk up to `BLOOMFALL.sln`), map load wrapped in `MapLoadException` (`map_file_missing` / `map_key_missing`), enemies.json stats parse (cinderling mandatory → `enemy_stats_missing`), wave-1 → SpawnQueue with `i * spawn_interval_ticks` dues, unknown vent id → `vent_id_unknown`. `Run(int seed)` signature kept.
- `tests/Bloomfall.Sim.Tests/FlowFieldTests.cs` — 8 tests (golden distances, sentinel, reroute, tie-break, blocked recompute, sealed-column beeline path).
- `tests/Bloomfall.Sim.Tests/EnemyMarchTests.cs` — 8 tests (cycles 4–8).
- `tests/Bloomfall.Sim.Tests/SimTests.cs` — round-trip extended; baseline `SameSeed_Advance_IdenticalState` untouched and green.

## Data changes (additive only)

- `data/enemies.json` — cinderling gains `hp: 20`, `leak_damage: 2`, `speed_tiles_per_sec: 3.0`, `movement: "ground"` + `$comment_m0_tuning` noting the invented M0 tuning target. Top-level `enemies` key kept; other roster entries untouched.
- `data/waves/heartwood.json` — wave 1 gains `vent: "vent_north"`, `spawn_interval_ticks: 30`, `composition: [{enemy: cinderling, count: 6}]`. Top-level `waves` key kept; waves 2–11 untouched.

## Full verification

- `dotnet build BLOOMFALL.sln` — 0 errors (net8.0 Sim + net10.0 Godot game project).
- `dotnet test tests/Bloomfall.Sim.Tests` — **53/53 passed**, 0 failed, 0 skipped.
- `ArchitectureTests` (4 guards) green: Sim has zero Godot dependencies, no unseeded `Random`, no transcendentals in rule code, data top-level keys intact.
- `MapGridLoaderTests`, `RngTests`, `SimTests` (including `SameSeed_Advance_IdenticalState`) all green.
- Pinned tick math confirmed: 3.0 tiles/sec × 1/60 = 0.050000004 tiles/tick → exactly 20 ticks/tile; wave-1 spawns at ticks 1/30/60/90/120/150; leaks at ticks 160/189/219/249/279/309; total leak damage 6 × 2 = 12 → SapLevel 100 → 88.

## Deviations

1. **Cycles 1–3 collapsed.** The plan's cycle-1 commit (`49717a5`) delivered BFS + golden distances; cycle-2 commit (`e45ae6b`) delivered `NextStep` + blocked-aware `Recompute` + tie-break/beeline together. The plan's exact pinned test names from cycles 2–3 (`BlockedTile_Unreachable_AndNeighborsReroute`, `Gradient_Step_TieBreakXBeforeY`, `SealedColumn_BeelineStepsWalkThroughWalls`) were added in a follow-up commit (`9469770`) rather than driving each cycle's red separately.
2. **Late-added pinned tests went straight green.** Cycles 3, 7, and 8's plan-pinned tests were written against already-existing implementations (red was only observable at compile/API level, CS1061/CS0246). Each was run and confirmed green as pinned; no behavior was changed to accommodate them.
3. **Sealed-column beeline path differs from the plan's expected sequence.** The plan expected `[5,1],[6,1]` (pure beeline), but the plan's own `NextStep` spec switches to gradient once a tile is reachable: from [4,0] the right side of the wall is reachable, so gradient takes over. Actual pinned path: `[1,0],[2,0],[3,0],[4,0],[5,0],[6,0],[6,1],[6,2]` — 8 steps, wall traversal at [3,0], same endpoint [6,2]. `FlowFieldTests.SealedColumn_BeelineStepsWalkThroughWalls` pins the actual path.
4. **Cycle 6 bug caught by its own red test.** First run of `Wave1_SpawnsSixCinderlingsOnPinnedSchedule` failed (2 enemies at tick 1): `Run.cs` read `spawn_interval_ticks` but generated consecutive dues (0,1,2,…) instead of `i * interval`. Fixed in the same cycle before committing.

## Open issues

- Cinderling stats (hp 20 / leak 2 / speed 3.0) are invented M0 tuning pinned by the plan (`$comment_m0_tuning` in data); later balance passes may retune without code changes.
- Flying/Burrower/Boss movement archetypes are `NotSupportedException` stubs by design (M3-004 / M6-001).
- Only wave 1 is wired; waves 2–11 data exists but has no composition/vent/interval yet.
- `src/Bloomfall.Game/project.godot` remains modified/uncommitted on the working tree — unrelated to this story, excluded from all commits per orchestrator instruction.