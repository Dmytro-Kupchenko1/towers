# Story Plan: M0-002-flow-field-enemy-march

## Restated story

As a developer, I want Cinderlings spawning from the North vent and marching to the
Heartwood via a BFS flow field, dealing leak damage to Sap Level on arrival, so the M0
exit criterion holds: you can watch a wave march and lose HP (ARCHITECTURE §8, M0).

Today `FlowField.Recompute()` (`src/Bloomfall.Sim/Pathing/FlowField.cs`) and `Sim.Step()`
(`src/Bloomfall.Sim/Core/Sim.cs`) are empty stubs; there is no `Enemy` entity, no spawn
queue, no movement archetypes, and no mutable Sap Level. This story implements the flow
field + gradient movement + leak rule + minimal wave-1 spawn wiring, entirely in
`Bloomfall.Sim` (net8.0, zero Godot), verified headlessly by tests. The Godot view that
makes the march *visible* is the next story (M0-003); this story is its sim-side
foundation.

## Acceptance criteria

1. **FlowField BFS.** `FlowField` holds a reference to a `MapGrid` and computes a BFS
   distance field from the Heartwood tile over walkable tiles (walkable = inside grid,
   not in `MapGrid.Blocked`):
   - `Distance[Heartwood tile] == 0`; each reachable tile gets its BFS distance
     (4-way orthogonal steps, blocked tiles excluded).
   - On the golden Heartwood map (24×16, Heartwood [12,8], no walls), `vent_north`
     [12,0] has distance 8 and `vent_east` [23,8] has distance 11 (Manhattan paths are
     unobstructed).
   - `Recompute()` reflects the current `Blocked` set: blocking a tile makes it
     unreachable (sentinel distance) and reroutes distances around it. Recompute is
     called whenever the obstacle set changes (branch walls + Maw tiles — the `Blocked`
     array is the single obstacle source, ARCHITECTURE §3.3).
2. **Sealed-lane beeline (never freeze).** If a lane is fully sealed (walls across it to
   the grid edge), tiles behind the seal are unreachable; an enemy on such a tile ignores
   remaining walls and beelines straight to the Heartwood (step toward it on the axis with
   the larger remaining delta, fixed tie-break order; walks through blocked tiles). The
   enemy always makes progress and always reaches the Heartwood.
3. **Enemy entity + Ground archetype.** New `Entities/Enemy.cs` (plain serializable class:
   enemy id, HP, leak damage, speed, tile position + sub-tile progress) and
   `Pathing/MovementArchetypes.cs` with a `Ground` movement implementation that follows
   the flow-field gradient (step to the orthogonally adjacent unblocked tile with the
   lowest distance; deterministic tie-break via `Vec2i.Orthogonals` order). Flying /
   Burrower / Boss are stub interfaces only (implemented in M3-004/M6-001).
4. **Cinderling spawn from North vent.** Wave 1 data (minimal, in `data/waves/heartwood.json`):
   6 Cinderlings from `vent_north` (GDD Appendix B wave 1). A `SpawnQueue`
   (`Waves/SpawnQueue.cs`, minimal) releases them on a fixed deterministic schedule —
   one Cinderling every 30 ticks (0.5 s; M0 tuning value pinned in the wave data). No
   WaveDirector logic (M3-002).
5. **Leak rule (GDD §10).** An enemy reaching the Heartwood tile deals its leak damage to
   Sap Level (Cinderling = 2) and is consumed (removed from the enemy list). Sap Level is
   mutable run state initialized from the map data (`heartwood.sap_level` = 100).
6. **Defeat at 0.** When Sap Level reaches 0, `RunState.Phase` becomes `RunPhase.Defeat`
   and `Sim.Step` stops spawning and moving enemies (terminal phase for M0; the full phase
   machine is M3-001).
7. **`Sim.Step` wired at fixed 60 Hz.** Each tick: spawn queue releases due enemies, each
   enemy advances by `speed × (1/60)` tiles along its gradient/beeline path, leak/defeat
   resolution runs. `Sim.Advance(N)` produces exactly `60·N` ticks of march progress
   (deterministic, no RNG needed — movement is fully deterministic).
8. **Data traceability.** `data/enemies.json` gains Cinderling stats: `hp: 20`,
   `leak_damage: 2` (GDD §10 table), and `speed_tiles_per_sec: 3.0` (new M0 tuning value —
   GDD §10 says only "Fast"; the tiles-per-second mapping is a documented tuning target
   that lives in data, not C#). `data/waves/heartwood.json` wave 1 gains composition
   (6 × cinderling) + vent (`vent_north`) + spawn interval; top-level `waves` key kept so
   `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape` still passes.
9. **RunState stays serializable.** `RunState` gains `SapLevel` (int) and the enemy list
   (plain serializable fields); a JSON round-trip test covers them (ARCHITECTURE §5).
10. **Boundaries green.** Zero Godot references in `Bloomfall.Sim`; no unseeded `Random`;
    no transcendentals (movement is + − × ÷ only); `dotnet build BLOOMFALL.sln` and
    `dotnet test tests/Bloomfall.Sim.Tests` fully green including all pre-existing suites.

## Scope

**IN:**
- `FlowField` BFS + unreachable-tile beeline policy + gradient query (ARCHITECTURE §3.3).
- `Enemy` entity, `Ground` movement archetype (Flying/Burrower/Boss stub interfaces).
- Minimal `SpawnQueue` + wave-1 composition/vent/spawn-interval data.
- Mutable Sap Level on `RunState` (init 100 from map data), leak rule, Defeat at 0.
- `Sim.Step` wiring: spawn + movement + leak + defeat at 60 Hz.
- `Run.cs` data wiring: load `data/maps/heartwood.json` (via existing `MapGridLoader`),
  Cinderling stats from `data/enemies.json`, wave-1 data from `data/waves/heartwood.json`.
- Tests: FlowFieldTests, enemy-march/leak/defeat tests, RunState round-trip extension.

**OUT:**
- Phase state machine beyond the Defeat transition (M3-001); Scouting/Tending/Victory.
- Full WaveDirector, vents-per-wave scheduling, season logic, wave rewards applied to the
  Sap wallet (M3-002; wave-1 `sap_reward` stays data-only).
- Branch grow/prune and Maw placement APIs — `Blocked` is mutated directly in tests; the
  automatic recompute-on-mutation wiring lands with the grow/prune stories.
- Enemy combat (HP loss from organisms), corpse piles, other enemy types, Flying/Burrower/Boss
  behavior (M1-003, M3-004).
- Godot rendering of the march (M0-003).

## Touchpoints

- `src/Bloomfall.Sim/Pathing/FlowField.cs` — implement BFS, recompute, distance/unreachable
  queries, gradient step. Needs a `MapGrid` reference (constructor or `Recompute(MapGrid)`).
- `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs` — new (ARCHITECTURE §2 layout).
- `src/Bloomfall.Sim/Entities/Enemy.cs` — new.
- `src/Bloomfall.Sim/Waves/SpawnQueue.cs` — new (ARCHITECTURE §2 layout).
- `src/Bloomfall.Sim/Core/Sim.cs` — `Step()` wiring; hold FlowField + SpawnQueue + enemies.
- `src/Bloomfall.Sim/Run.cs` — data loading and system wiring (aggregate root).
- `src/Bloomfall.Sim/Core/RunState.cs` — add `SapLevel` + enemies list.
- `data/enemies.json` — Cinderling hp/leak_damage/speed.
- `data/waves/heartwood.json` — wave-1 composition, vent, spawn interval.
- `tests/Bloomfall.Sim.Tests/` — new `FlowFieldTests.cs` + march/leak tests; extend
  `SimTests.RunState_SerializesAndRoundTrips`.
- No changes to `Bloomfall.Game` (M0-003), `MapGridLoader` (already done), or docs.

## Dependencies & constraints

- **depends-on:** `M0-001-data-driven-map-load` — frontmatter lists it and its state is
  `done` (PR #1 merged, commit ccedb42). No ordering conflict.
- **Knowledge read-back (2026-12-m0-001):** reference vents by pinned ids `vent_north` /
  `vent_east` and lane ids verbatim; golden map geometry is 24×16, Heartwood [12,8] sap 100,
  lane_north column 12 (y 1–6), lane_east row 8 (x 22–14), 12 lattice segments; the loader
  fails fast with `MapLoadException(FilePath, Field, RuleId)`. Any geometry change must
  update the golden file and `MapGridLoaderTests` together (not needed here).
- **GDD §10 (source of truth):** Cinderling HP 20, Speed "Fast", leak dmg 2; leak rule —
  enemy reaching Heartwood deals leak damage to Sap Level and is consumed; Heartwood starts
  at 100 Sap Level (also in the CONSISTENCY_AUDIT verified-consistent ledger).
- **GDD Appendix B wave 1:** 6 Cinderlings, North vent.
- **ARCHITECTURE §3.3:** BFS flow field from Heartwood, recompute on obstacle-set change
  (branch walls + Maw tiles); unreachable-tile beeline policy; Ground follows gradient,
  light local steering (skip for M0 — pure gradient is enough); no per-enemy A*.
- **ARCHITECTURE §3.4:** Enemy is a plain C# entity class.
- **ARCHITECTURE §3.1 / AGENTS.md:** fixed 60 Hz tick (`TickClock` already exists); Tending
  freeze is M3-001 — M0 `Step` runs unconditionally.
- **ARCHITECTURE §3.14 / AGENTS.md determinism:** no unseeded `Random`; this story needs no
  RNG at all (spawn schedule and gradient movement are fully deterministic); rule code uses
  only + − × ÷ sqrt — no transcendentals (beeline uses axis signs, no `sqrt` needed).
- **ARCHITECTURE §5:** `RunState` fully serializable — Sap Level and enemies must round-trip.
- **ARCHITECTURE §2 / AGENTS.md:** sim in `Bloomfall.Sim/<System>/` folders wired from
  `Run.cs`; all game numbers in `data/` JSON; zero Godot deps in the sim.
- **CONSISTENCY_AUDIT:** no contradictions touch this story (leak dmg 2 and Sap Level 100
  are ledger-verified). No GDD numbers changed.
- **Existing guards:** `ArchitectureTests` source-scanning guards (no `new Random(`, no
  transcendentals, XML-comment stripping) and data-shape guards must keep passing.
- **Knowledge 2026-12-backlog-001:** the git remote now exists (outdated note) — PR flow is
  unblocked for step 6; not a planning constraint.

## Risks & open questions

- **Sap Level ownership:** `Heartwood` is an immutable record carrying `SapLevel` (starting
  value from map data). The *live* mutable value must live in `RunState` (serializable,
  checkpoint-friendly). Pin: `RunState.SapLevel` initialized from
  `grid.Heartwood.SapLevel` at run construction; the record's value is the starting value
  only. Do not mutate the record.
- **Speed is a new number.** GDD §10 gives qualitative tiers only ("Fast"). Pinning
  Cinderling Fast = 3.0 tiles/sec (≈ 2.7 s to march the 8-tile North lane) as an M0 tuning
  target in `data/enemies.json`; later balance passes may retune. Same for the 30-tick spawn
  interval (pinned in wave data). These are the only invented numbers; everything else
  traces to GDD §10 / Appendix B.
- **`Sim`'s default empty map:** `Sim.cs` does `grid ?? new MapGrid()` — a 24×16 grid with
  no Heartwood. FlowField/march must no-op gracefully when `Heartwood == null` (no spawns,
  no movement) so existing `SimTests` stay green; `Run` should load the golden map.
- **FlowField API change:** current class has no `MapGrid` reference; giving it one (or
  passing the grid to `Recompute`) ripples into any test that constructs it — keep the
  parameterless-ish construction working or update call sites deliberately.
- **Recompute trigger is manual in M0:** there is no grow/prune API yet, so tests mutate
  `Blocked` and call `Recompute()` explicitly. Automatic invalidation-on-mutation belongs
  to the branch/Maw stories; don't build a hidden event system here.
- **Beeline semantics:** "beeline straight" has no GDD-pinned path shape; pin Manhattan
  stepping with fixed axis priority (larger remaining delta first, X before Y on ties) so
  tests are exact and determinism holds.
- **enemies.json schema growth:** the file's TODO already calls for full §10 stats; adding
  Cinderling fields now is consistent, but keep the top-level `enemies` key and don't restructure.
- **Waves file shape:** `data/waves/heartwood.json` currently has only `sap_reward` per wave
  and an empty `vents_by_wave`; adding composition/vent/spawn-interval fields to wave 1 must
  keep the top-level `waves` key (ArchitectureTests guard).

## Suggested test strategy

- **Project:** `tests/Bloomfall.Sim.Tests` (xunit, no Godot).
- **New `FlowFieldTests.cs`** (small hand-built `MapGrid`s via the full constructor — e.g.
  7×5 with a Heartwood, plus the golden map for distance spot-checks):
  - BFS distances exact on an open grid (Heartwood 0; vent_north 8 on golden map).
  - Blocking a tile → that tile unreachable (sentinel), neighbors reroute; `Recompute()`
    after a `Blocked` change reflects it.
  - Fully sealed lane → tiles behind the seal unreachable; beeline step walks through the
    wall and reaches the Heartwood (never freezes).
- **New march/leak tests** (e.g. `EnemyMarchTests.cs`), driving a `Run`/`Sim` loaded with
  the golden map + Cinderling data:
  - Wave 1 spawns exactly 6 Cinderlings from `vent_north` on the pinned schedule
    (`Advance` tick-exact).
  - An undefended march reaches the Heartwood and leaks exactly 2 Sap Level per Cinderling;
    enemy is consumed.
  - Sap Level 100 → 0 after enough leaks → `RunPhase.Defeat`; stepping stops.
  - Determinism: same seed, same `Advance` sequence → identical enemy positions/Sap Level.
- **Extend `SimTests.RunState_SerializesAndRoundTrips`** (or add a sibling test) for
  `SapLevel` + enemies round-trip.
- **Verification:** `dotnet build BLOOMFALL.sln` and `dotnet test tests/Bloomfall.Sim.Tests`
  — all pre-existing suites (ArchitectureTests, MapGridLoaderTests, RngTests, SimTests)
  must stay green. No manual checks required; everything is verifiable by `dotnet test`.