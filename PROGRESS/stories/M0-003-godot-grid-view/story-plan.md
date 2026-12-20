# Story Plan: M0-003-godot-grid-view

## Restated story

As a developer, I want a Godot scene rendering the Heartwood grid, vents, Root Nodes,
Heartwood and marching Cinderlings with interpolated transforms, so the sim is visible
and M0 is complete (ARCHITECTURE §8 exit criterion: "You can watch a wave march and lose HP").

M0-001 (data-driven map) and M0-002 (flow field + Cinderling march + leak damage) are done:
`Run(seed)` constructs the golden Heartwood map (24×16, Heartwood [12,8], 8 Root Nodes,
`vent_north`/`vent_east`), and `Sim.Step` spawns 6 Cinderlings from `vent_north` on the
pinned schedule (ticks 1/30/…/150), marches them 3.0 tiles/sec via the BFS gradient, and
deals 2 leak damage each (Sap Level 100 → 88, Defeat at 0). Today `Scenes/Boot.cs` constructs
a `Run` and drives `Sim.Advance` from `_Process` — nothing renders. This story adds the thin
Godot view layer (`Bloomfall.Game`, net10.0): a placeholder `GridRenderer`, a `ViewSync`
with `Alpha` interpolation and pooled enemy views, and a minimal HUD (Sap Level, wave, tick).
Views are read-only projections of the sim (ARCHITECTURE §9); production sprites and the
2.5D camera land in M1-004.

## Acceptance criteria

1. **GridRenderer draws the golden map from sim state, not hardcoded geometry.** A
   `GridRenderer` (ARCHITECTURE §2 `View/GridRenderer.cs`) builds, once at scene setup, from
   `run.Sim.Grid`: the 24×16 tile grid, the 2 vents (`data/maps/heartwood.json` ids
   `vent_north`/`vent_east`), the 8 Root Nodes, the Heartwood, and a subtle lane tint from
   `Grid.Lanes`. Placeholder colored quads are fine (production sprites are M1-004); the grid
   is static, so it is built once — no per-frame rebuild or redraw. Tile size pinned at 64 px
   (presentation constant, not a game number): world is 1536×1024 px, tile center =
   `(tile.X + 0.5, tile.Y + 0.5) × 64`, top-down 2D (Boot is `Node2D`; the 2.5D angled camera
   is ARCHITECTURE §10 open question 1, deferred).
2. **ViewSync: one pooled view per sim enemy.** `ViewSync` (ARCHITECTURE §2 `View/ViewSync.cs`)
   keeps `Dictionary<int, EnemyView>` keyed by `Enemy.Id`. Each `Sync(run)` call assigns a view
   to every enemy in `RunState.Enemies`, creating views from a pool when new; enemies removed
   by the leak rule release their views back to the pool. Pool reuse is observable: repeated
   spawn → leak cycles do not grow the total view count. No per-frame allocations in the sync
   path (ARCHITECTURE §7): dictionaries/pools/lists are reused, no LINQ allocations, no string
   formatting.
3. **Alpha interpolation (ARCHITECTURE §3.1, §4.1).** Enemy render position =
   `TileCenter(Tile) + nextStepDir × clamp(Progress + SpeedTilesPerSec × TickClock.Dt × Alpha,
   0, 1)` in tile units, × 64 px to world space. `nextStepDir` is the unit orthogonal vector
   toward `Sim.Field.NextStep(enemy.Tile, heartwood.Tile)` — the same read-only query the sim
   movement uses (gradient step, beeline fallback on sealed tiles), so the view never diverges
   from sim movement. `Alpha` is read from `Sim.Alpha` (exposed `TickClock.Alpha`, [0,1);
   `TickClock.Dt = 1f/60`); the view layer calls `Sim.Advance` only where Boot already does,
   and never steps the sim itself. Worked pin: a Cinderling at `Tile=[12,1]`, `Progress=0.5`,
   `Alpha=0.5`, speed 3.0 → extrapolation `3.0 × (1/60) × 0.5 = 0.025` tiles,
   `t = clamp(0.525, 0, 1) = 0.525`, next step `[12,2]` (down column 12) → render position
   `(12.5, 1.5) + (0,1) × 0.525 = (12.5, 2.025)` tiles = `(800, 129.6)` px (float-exact
   `t ≈ 0.525000002` because `1f/60f` is not exact — see test strategy for the tolerance).
4. **HUD minimal readout.** A `CanvasLayer` HUD (ARCHITECTURE §2 `Ui/` folder) with three
   `Label`s: **Sap Level** = `RunState.SapLevel` (mutable live value, not the immutable
   `Heartwood` record), **Wave** = `RunState.Wave` (displays 0 honestly until M3-002 wires the
   WaveDirector — no invented wave counter), **Tick** = `Sim.Tick`. Label text updates only
   when the displayed value changes (no per-frame string allocation).
5. **Run data-root resolution for the Godot context.** `Run` gains an optional `dataRoot`
   constructor parameter (explicit root wins; otherwise the existing repo-root walk, with the
   `MapLoadException` fail-fast contract preserved). Boot calls
   `Project.GetResourcePath("res://res/data")` and passes the result as `Run`'s `dataRoot`:
   `tools/SyncData` copies `data/` → `src/Bloomfall.Game/res/data`, and Godot's `res://` maps
   to the project root (`src/Bloomfall.Game/`), so the synced data lives at `res://res/data`
   — not `res://data` (which would resolve to `src/Bloomfall.Game/data`, existing in neither
   editor nor export builds). If the resolved path has no `maps/heartwood.json` (e.g. SyncData
   not yet run in the editor), Boot falls back to the existing `Run(seed)` repo-root walk so
   editor runs work before the first SyncData. `Bloomfall.Sim` stays zero-Godot (no Godot API
   in `Run.cs`; Boot does the `res://` resolution). Headless tests construct `Run` with an
   explicit data root.
6. **Views never mutate sim state (ARCHITECTURE §9).** No view code writes to `RunState`,
   `MapGrid` (including `Blocked`), `FlowField`, or phase. Verifiable: a JSON snapshot of
   `RunState` is byte-identical before and after any number of `Sync` calls, including across
   spawn and leak ticks.
7. **No sim logic in the view layer.** The view reads `RunState`/`Sim`/`MapGrid`/`FlowField`
   and draws; all rule decisions (when enemies spawn, which tile is next, leak damage) stay in
   `Bloomfall.Sim`. No game numbers are invented: tile size 64 px is the only new constant and
   is presentation-only; every HUD value comes from sim state at runtime. No `data/` changes.
8. **Build and tests green.** `dotnet build BLOOMFALL.sln` green (including the Godot
   net10.0 project); `dotnet test tests/Bloomfall.Sim.Tests` fully green (all pre-existing
   suites untouched or additive); new `tests/Bloomfall.Game.Tests` (net10.0 xunit) green —
   see test strategy.
9. **Manual runtime check (deferred — Godot editor not installed on this machine).** On a
   machine with Godot 4.8: open `Scenes/Boot.tscn`, run, and watch Cinderlings spawn from
   `vent_north`, march down column 12 to the Heartwood, and the HUD Sap Level drop by 2 per
   leak (100 → 98 → … → 88 after all 6). This is the M0 exit criterion; on this machine it is
   satisfied by build-green + the headless view tests, and flagged for the human reviewer.

## Scope

**IN:**
- `src/Bloomfall.Game/View/GridRenderer.cs`, `ViewSync.cs`, `EnemyView.cs` + pure helpers
  (`ViewMath` tile→world mapping, enemy interpolation; a generic view pool) — ARCHITECTURE §2.
- `src/Bloomfall.Game/Ui/Hud.cs` — minimal CanvasLayer HUD (Sap Level, wave, tick).
- `src/Bloomfall.Game/Scenes/Boot.cs` — wire `Run` + GridRenderer + ViewSync + HUD; keep
  `_Process` → `Sim.Advance`, then `Sync`. Scene graph built in code (no hand-edited .tscn
  beyond the existing minimal Boot.tscn, since the editor is unavailable).
- `src/Bloomfall.Sim/Run.cs` — optional `dataRoot` parameter (the only sim change; keeps zero
  Godot). Run.cs's own comment assigns Godot-context path resolution to M0-003.
- New `tests/Bloomfall.Game.Tests` project (+ sln entry) for headless view-logic tests.
- Camera2D centered on the grid (code-created) so the 24×16 board is visible in the viewport.

**OUT:**
- Production sprites, MultiMesh/instanced-quad tile rendering, the 2.5D angled camera
  (M1-004 sprite-sheet cut pass; ARCHITECTURE §4.1, §10 Q1/Q2).
- Organism views, Root Node occupancy visuals beyond static markers (M1-002), projectile views
  (M1-003), corpse piles (M1-003).
- WaveDirector, wave counter advancement, Scouting/Tending phases (M3-001/M3-002); the HUD
  wave label shows `RunState.Wave` as-is (0 in M0).
- Full HUD (Sap/Compost wallets, Fertility meter, tool belt, sample rack, Feral chips, Tree
  Mood — ARCHITECTURE §4.3; M7-002 completes it), input/GameCommand layer (M3+).
- Soil tint / rot decals / fertility visuals (M2-001+), audio (M7-003).
- `project.godot` changes — the unrelated uncommitted tweak on main is out of story scope;
  the implementer must not revert or build on it. `.godot/` cache stays gitignored.
- `tools/SyncData` code changes (already works; it just must be run before any Godot export).

## Touchpoints

- `src/Bloomfall.Game/View/` — new: `GridRenderer.cs`, `ViewSync.cs`, `EnemyView.cs`,
  `ViewMath.cs` (+ pooling helper). ARCHITECTURE §2 names exactly these.
- `src/Bloomfall.Game/Ui/Hud.cs` — new (ARCHITECTURE §2 `Ui/` folder).
- `src/Bloomfall.Game/Scenes/Boot.cs` — wiring only; `_Ready` builds children in code,
  `_Process` stays `Advance` + `Sync` + HUD refresh.
- `src/Bloomfall.Game/Scenes/Boot.tscn` — unchanged (minimal Node2D root + script); children
  constructed in code to avoid hand-editing scenes without the editor.
- `src/Bloomfall.Sim/Run.cs` — `dataRoot` overload; `FindRepoRoot` kept as fallback. No other
  sim changes (`Sim.Alpha`, `Sim.Field.NextStep`, `Sim.Grid`, `RunState` already expose what
  the view needs).
- `BLOOMFALL.sln` — add `tests/Bloomfall.Game.Tests`.
- `tests/Bloomfall.Game.Tests/` — new test project (net10.0, xunit, ProjectReference →
  `Bloomfall.Game`, which transitively brings `Bloomfall.Sim`).
- No `data/` changes; no `tools/` changes; no docs changes.

## Dependencies & constraints

- **depends-on:** `M0-002-flow-field-enemy-march` — frontmatter lists it; state is `done`
  (PR #2 merged, e074063). `M0-001` (transitive) also done. No ordering conflict.
- **ARCHITECTURE §4.1:** `ViewSync` — one node per sim entity, transform interpolated per
  frame; pooled views for enemies. §3.1: fixed 60 Hz tick, render interpolates with `Alpha`
  (`TickClock.Alpha`, already exposed via `Sim.Alpha`).
- **ARCHITECTURE §7:** Godot side — pooled views, no per-frame string lookups or allocations
  in `ViewSync`; enemies move via sim transforms (no physics bodies).
- **ARCHITECTURE §9 (sim/view desync):** single source of truth = sim; views are read-only
  projections. The view never mutates `RunState`/`MapGrid`/`FlowField`.
- **ARCHITECTURE §2:** file layout — `View/` and `Ui/` folders in `Bloomfall.Game`; Boot.tscn
  is the entry scene (already `run/main_scene` in project.godot).
- **AGENTS.md boundaries:** `Bloomfall.Sim` net8.0 zero Godot (the `dataRoot` change keeps it
  Godot-free); `Bloomfall.Game` Godot.NET.Sdk net10.0; game numbers live in `data/` (none
  added — 64 px tile size is presentation, HUD values are runtime sim state).
- **Determinism (ARCHITECTURE §3.14):** the view adds no RNG and no sim ticks; interpolation
  is a pure read of `Progress`/`Alpha`/`SpeedTilesPerSec` — same sim state → same render.
  No transcendentals needed (orthogonal unit steps, no sqrt).
- **GDD / CONSISTENCY_AUDIT:** Heartwood 100 Sap Level and Cinderling leak damage 2 are
  ledger-verified; the HUD reads them from sim state, so no GDD numbers are touched. Wave 1 =
  6 Cinderlings from `vent_north` (Appendix B, already wired by M0-002).
- **Knowledge 2026-12-m0-001:** golden geometry — Heartwood [12,8], Root Node ring = 8
  Moore-neighbors, `vent_north` [12,0], `vent_east` [23,8], lanes column 12 (y 1–6) and row 8
  (x 22–14). Reference map features by id/coords from `data/maps/heartwood.json`, not literals.
- **Knowledge 2026-12-m0-002:** march timing pins — spawns release at ticks 1/30/…/150, first
  leak at tick 160, all 6 leaked by tick 309, Sap Level 100 → 88. Use these ticks to drive
  headless view tests deterministically. `tools/SyncData` must run before any Godot export
  build (relevant to the `res://res/data` resolution, AC 5).
- **Existing guards:** `ArchitectureTests` (sim zero-Godot, no unseeded Random, no
  transcendentals, data shapes) and all M0-001/M0-002 suites must stay green.
- **Uncommitted state on main:** `src/Bloomfall.Game/project.godot` has an unrelated tweak and
  `PROGRESS/` files are modified — leave both alone; the story branch carries only view code.

## Risks & open questions

- **GodotSharp in headless tests:** `tests/Bloomfall.Game.Tests` references the Godot SDK
  project. GodotSharp structs (Vector2, etc.) and pure classes work fine without the engine;
  engine-backed node creation (`new Node2D()`, `AddChild`) may require runtime init. Mitigation:
  all testable logic (tile→world math, interpolation formula, pool bookkeeping, RunState
  immutability via a node-agnostic sync core) lives in pure helpers; Godot node wiring is
  verified by `dotnet build` + the deferred manual editor run. If `new Node2D()` proves
  unusable in xunit, ViewSync tests exercise the pool/dictionary logic through the pure core
  and node attachment stays build-verified — documented, not a blocker.
- **No Godot editor on this machine:** the M0 exit criterion ("watch a wave march") cannot be
  runtime-verified here. AC 9 defers it explicitly; build-green + headless tests are the
  machine-verifiable proxy. Flag for the human reviewer (step 6) rather than claiming visual
  proof.
- **Alpha extrapolation clamps at tile boundaries:** `clamp(Progress + speed·Dt·Alpha, 0, 1)`
  caps `t` at 1, placing the render position at `TileCenter(Tile) + dir × 1` — the next tile's
  center along the *current* direction — instead of pre-empting the next tile's direction. The
  visible snap happens when the sim crosses the boundary and `NextStep`'s direction changes
  (gradient turn). Acceptable for M0 placeholder art; smooth boundary continuity (lookahead to
  `NextStep` of the extrapolated tile) is polish for the sprite pass. Pinned so the formula is
  exact and testable.
- **`RunState.Wave` is 0 in M0** (no WaveDirector until M3-002). The HUD shows 0 honestly;
  inventing a wave counter in the view would be sim logic in the view layer.
- **Run data-root:** the repo-root walk works in editor/test contexts but breaks in export
  builds (no `BLOOMFALL.sln` next to the export). The `dataRoot` overload + Boot's
  `res://res/data` resolution covers it (SyncData copies `data/` → `src/Bloomfall.Game/res/data`
  and `res://` maps to the project root); requires `tools/SyncData` before export (known
  convention, knowledge note 5 of M0-002). If `res://res/data` lacks `maps/heartwood.json`
  (SyncData not yet run), Boot falls back to the repo-root walk so editor runs still work.
- **Per-frame allocation discipline:** HUD label text is the only string-producing code; pin
  "update only on value change" so a steady-state frame allocates nothing in the view layer.
- **Boot.tscn vs code-built scene graph:** hand-editing .tscn without the editor risks format
  errors; code construction in `_Ready` is safer and keeps Boot.tscn untouched. If the
  implementer prefers .tscn children, keep it minimal and build-verify.

## Suggested test strategy

- **New project `tests/Bloomfall.Game.Tests`** (net10.0, xunit, ProjectReference →
  `Bloomfall.Game`; add to sln):
  - `ViewMathTests` — exact values: `TileToWorld([0,0])` and tile centers at 64 px; golden-map
    spot checks (`TileCenter([12,8])` Heartwood, `TileCenter([12,0])` vent_north);
    `EnemyRenderPosition` for a Cinderling at `Tile=[12,1]`, `Progress=0.5`, `Alpha=0.5`,
    speed 3.0: extrapolation = `3.0 × (1/60) × 0.5 = 0.025` tiles, `t = 0.525` (float-exact
    `t ≈ 0.525000002` since `1f/60f` is not exact), next step `[12,2]` down column 12 →
    render position = `TileCenter([12,1]) + (0,1) × 0.525 = (12.5, 2.025)` tiles =
    `(800, 129.6)` px — assert with a small float tolerance (±1e-4 tiles) so the test is not
    brittle against the `1f/60f` representation; plus the clamp case
    `Progress + extrapolation ≥ 1` → offset exactly 1 tile.
  - `ViewPoolTests` — acquire/release/reuse: N acquires, release all, re-acquire → same
    instances, count never grows.
  - `ViewSyncTests` — drive a real golden-map `Run` (explicit data root) with
    `Sim.Advance` to pinned ticks from the M0-002 knowledge (tick 30 → 1 enemy alive; tick 160+
    → first leak): view count equals `RunState.Enemies.Count` after each sync; leaked enemies'
    views return to the pool; `RunState` JSON snapshot identical before/after syncs (AC 6).
  - `RunDataRootTests` — `Run(seed, dataRoot: <repo data dir>)` constructs; missing root/file
    still fails fast with `MapLoadException` (existing contract preserved).
- **Existing suites:** `dotnet test tests/Bloomfall.Sim.Tests` must stay fully green
  (ArchitectureTests guards included — the `Run.cs` change keeps zero-Godot and no-RNG rules).
- **Verification commands:** `dotnet build BLOOMFALL.sln`; `dotnet test
tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests`. Manual editor run
(deferred, AC 9) is the only non-dotnet check.