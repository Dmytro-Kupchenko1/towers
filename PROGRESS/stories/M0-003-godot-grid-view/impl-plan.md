# Implementation Plan: M0-003-godot-grid-view

Grounded in: approved `story-plan.md` + `story-evaluation.md` (APPROVED, incl. the two
implementer notes), `Run.cs`, `Sim.cs`, `TickClock.cs`, `RunState.cs`, `Enemy.cs`,
`FlowField.cs`, `MapGrid.cs`, `Vec2i.cs`, `Scenes/Boot.cs`, `Scenes/Boot.tscn`,
`Bloomfall.Game.csproj`, `tests/Bloomfall.Sim.Tests/` (ArchitectureTests, EnemyMarchTests),
`data/maps/heartwood.json`, `tools/SyncData/Program.cs`, knowledge notes m0-001/m0-002.
Verification commands: `dotnet build BLOOMFALL.sln`, `dotnet test tests/Bloomfall.Sim.Tests`,
`dotnet test tests/Bloomfall.Game.Tests` (new). .NET SDK 10.0.405 confirmed on this machine.

## Criterion → test map

| AC | Acceptance criterion | Test(s) | Verification |
|----|----------------------|---------|--------------|
| 1 | GridRenderer builds golden map from sim state, once | `GridFeatureLayoutTests` (Game.Tests): vents `vent_north [12,0]`/`vent_east [23,8]`, 8 root nodes, Heartwood `[12,8]`, lane tiles from `Grid.Lanes`, 24×16 — all derived from `MapGridLoader.Load(golden)` | `dotnet test tests/Bloomfall.Game.Tests --filter GridFeatureLayoutTests`; node drawing build-verified (`dotnet build BLOOMFALL.sln`) |
| 2 | One pooled view per enemy, `Dictionary<int, EnemyView>`, no per-frame growth | `ViewPoolTests` (acquire/release/reuse, `TotalCreated` invariant); `ViewSyncTests.ViewCount_MatchesEnemyCount_AtPinnedTicks` (tick 1→1, 30→2, 150→6, 160→5 active+1 pooled, 309→0 active+6 pooled, `TotalCreated == 6`) | Game.Tests |
| 3 | Alpha interpolation, pinned formula | `ViewMathTests`: `TileCenter` pins; extrapolation pin Tile=[12,1], Progress=0.5, Alpha=0.5, speed 3.0 → **(800, 129.6) px** (float-exact `t ≈ 0.525000002`, tolerance ±0.01 px ≪ ±1e-4-tile contract); clamp case `t == 1` → next tile center exactly | Game.Tests; `ViewSyncTests.RenderPositions_MatchViewMath` cross-checks against a real `Run` |
| 4 | Minimal HUD (Sap Level / Wave / Tick), update-on-change | `HudLabelTests`: initial `("Sap Level: 100", "Wave: 0", "Tick: 0")`; after 160 ticks `("Sap Level: 98", "Wave: 0", "Tick: 160")` (Wave honest 0 until M3-002) | Game.Tests; label-caching wiring build-verified |
| 5 | `Run` dataRoot overload + Boot `res://res/data` resolution | `RunDataRootTests` (Sim.Tests): explicit data root constructs + marches identically; missing map file → `MapLoadException map_file_missing`; missing `enemies.json`/waves → raw `FileNotFoundException` (actual per-file behavior, evaluator note); `Run(seed)` repo walk unchanged | Sim.Tests + build; Boot's `Project.GetResourcePath` wiring build-verified, deferred editor run (AC 9) |
| 6 | Views never mutate sim state | `ViewSyncTests.RunStateSnapshot_ByteIdenticalAroundSyncs`: `JsonSerializer.Serialize(RunState)` identical before/after syncs across spawn and leak ticks (tick 1, 30, 160, 309) | Game.Tests |
| 7 | No sim logic in view layer, no invented numbers | `ViewSyncTests` drive a real golden-map `Run` (view reads sim state; `Field.NextStep` reused); no `data/` changes; 64 px is the only new constant | build + both suites green |
| 8 | Build + tests green (incl. new Game.Tests) | all three verification commands | final cycle |
| 9 | Manual editor run (deferred — no Godot editor here) | — | flagged for step 6 reviewer with the `.pck` caveat (evaluator note) |

## TDD cycles

Shared test helpers (created in Cycle 1, reused): `RepoRoot()` walk to `BLOOMFALL.sln`
(same pattern as `EnemyMarchTests`), `AdvanceTicks(sim, n)` → `for n × sim.Advance(TickClock.Dt)`
(float-exact convention pinned by M0-002), `GoldenDataDir => Path.Combine(RepoRoot(), "data")`.

### Cycle 1: Scaffold `tests/Bloomfall.Game.Tests`

- Failing test: `tests/Bloomfall.Game.Tests/TestProjectSmokeTests.cs` —
  `Smoke_GodotSharpAndSimReferencesResolve`: asserts `new MapGrid().Width == 24`
  (transitive `Bloomfall.Sim`), `new Godot.Vector2(1, 2).X == 1f` (GodotSharp structs
  usable headless), and `JsonSerializer.Serialize(new RunState())` round-trips (AC 6
  viability, M0-002 knowledge note 3). Red: project does not exist yet (build fails).
- Minimal implementation:
  - `tests/Bloomfall.Game.Tests/Bloomfall.Game.Tests.csproj`: `Microsoft.NET.Sdk`,
    `net10.0`, Nullable, `IsPackable=false`, `Microsoft.NET.Test.Sdk 17.11.1`,
    `xunit 2.9.2`, `xunit.runner.visualstudio 2.8.2` (same versions as Sim.Tests),
    `ProjectReference → ../../src/Bloomfall.Game/Bloomfall.Game.csproj`.
  - `dotnet sln BLOOMFALL.sln add tests/Bloomfall.Game.Tests/Bloomfall.Game.Tests.csproj`.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln` (green incl. Godot net10.0 project) →
  `dotnet test tests/Bloomfall.Game.Tests` (red→green). Also record whether
  `new Godot.Node2D()` constructs under xunit — if it throws, the pinned pure-core
  design (Cycle 5) is the documented fallback and node attachment stays build-verified.

### Cycle 2: `ViewMath` — tile→world mapping + interpolation formula

- Failing test: `tests/Bloomfall.Game.Tests/ViewMathTests.cs`:
  - `TileCenter_IsHalfTileTimesTileSize`: `TileCenter([0,0]) == (32, 32)` px.
  - `GoldenMap_SpotChecks`: `TileCenter([12,8]) == (800, 544)` px (Heartwood),
    `TileCenter([12,0]) == (768, 32)` px (vent_north), `TileCenter([23,8]) == (1504, 544)` px
    (vent_east) — golden geometry from M0-001 knowledge note 3.
  - `EnemyRenderPosition_PinnedExtrapolation`: tile `[12,1]`, nextStep `[12,2]` (verified:
    BFS distance 6 vs siblings 8), Progress 0.5, speed 3.0, Alpha 0.5 → extrapolation
    `3.0 × (1/60) × 0.5 = 0.025`, `t = clamp(0.525, 0, 1) ≈ 0.525000002` float-exact,
    dir `(0,1)` → `(12.5, 2.025)` tiles = **(800, 129.6) px**, tolerance ±0.01 px.
  - `EnemyRenderPosition_ClampsAtOneTile`: Progress 0.98, speed 3.0, Alpha 1.0 →
    extrapolation ≥ 1 → `t == 1` exactly → position == `TileCenter([12,2]) == (800, 160)` px.
- Minimal implementation: `src/Bloomfall.Game/View/ViewMath.cs` — static pure class:
  `TileSizePx = 64f` (presentation constant, the only new number);
  `TileCenter(Vec2i) → Vector2` (`(x + 0.5, y + 0.5) × 64`);
  `EnemyRenderPosition(Vec2i tile, Vec2i nextTile, float progress, float speedTilesPerSec, float alpha) → Vector2`:
  `t = Math.Clamp(progress + speedTilesPerSec × TickClock.Dt × alpha, 0f, 1f)`;
  `dir = nextTile − tile` (unit orthogonal); position = `TileCenter(tile) + dir × t × 64`.
  No transcendentals, no RNG, no allocation.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln` →
  `dotnet test tests/Bloomfall.Game.Tests --filter ViewMathTests` (red→green).

### Cycle 3: `ViewPool<T>` — generic pool with observable reuse

- Failing test: `tests/Bloomfall.Game.Tests/ViewPoolTests.cs`:
  - `Acquire_Release_Reacquire_ReusesInstances`: pool with factory counting creations;
    acquire 3 (`TotalCreated == 3`), release all (`FreeCount == 3`), re-acquire 2 →
    same instances by reference, `TotalCreated` still 3.
  - `TotalCreated_NeverExceedsMaxConcurrent`: interleaved acquire/release across 10 cycles,
    `TotalCreated == 3` (max concurrent) throughout.
- Minimal implementation: `src/Bloomfall.Game/View/ViewPool.cs` — pure generic
  `ViewPool<T> where T : class`: `ViewPool(Func<T> factory)`, `Acquire()` (pop free list
  or create), `Release(T)`, `FreeCount`, `TotalCreated`. Backing `List<T>`/`Stack<T>`
  reused, no LINQ.
- Data changes: none.
- Verify: `dotnet test tests/Bloomfall.Game.Tests --filter ViewPoolTests` (red→green).

### Cycle 4: `Run` dataRoot overload (the only sim change)

- Failing test: `tests/Bloomfall.Sim.Tests/RunDataRootTests.cs`:
  - `ExplicitDataRoot_ConstructsAndMarchesIdentically`: `new Run(1234, GoldenDataDir)` →
    AdvanceTicks 160 → Sap 98, 5 enemies; same pins as `Run(1234)` repo walk
    (M0-002 knowledge note 1).
  - `NullDataRoot_KeepsRepoWalk`: `new Run(1234)` unchanged (regression guard).
  - `MissingMapFile_FailsFast_MapLoadException`: dataRoot = empty temp dir →
    `MapLoadException` rule `map_file_missing` (existing contract preserved).
  - `MissingEnemiesJson_ThrowsRawFileNotFoundException`: dataRoot containing only
    `maps/heartwood.json` → raw `FileNotFoundException` from `File.ReadAllText`
    (Run.cs line 45 — evaluator note: assert actual per-file behavior, do NOT extend the
    `MapLoadException` contract).
  - `MissingWavesJson_ThrowsRawFileNotFoundException`: maps + enemies present, no
    `waves/heartwood.json` → raw `FileNotFoundException` (Run.cs line 67).
- Minimal implementation: `src/Bloomfall.Sim/Run.cs` — change constructor to
  `public Run(int seed, string? dataRoot = null)`; `string dataDir = dataRoot ?? Path.Combine(FindRepoRoot(), "data");`
  and replace the three `Path.Combine(root, "data", …)` sites with `dataDir`. `dataRoot` is
  the data directory itself (Boot passes `res://res/data`). `FindRepoRoot` kept as fallback;
  no Godot API, no RNG, no transcendentals → ArchitectureTests guards stay green.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln` → `dotnet test tests/Bloomfall.Sim.Tests`
  (red→green; full suite incl. ArchitectureTests + EnemyMarchTests stays green).

### Cycle 5: `ViewSync` — pooled views keyed by `Enemy.Id`, Alpha interpolation, read-only

- Failing test: `tests/Bloomfall.Game.Tests/ViewSyncTests.cs` — drives a real golden-map
  `Run(1234, GoldenDataDir)` with `AdvanceTicks`:
  - `ViewCount_MatchesEnemyCount_AtPinnedTicks`: tick 1 → 1 view; tick 30 → 2 views;
    tick 150 → 6 views; tick 160 (first leak, M0-002 pin) → 5 active + 1 pooled;
    tick 309 (last leak) → 0 active + 6 pooled, `TotalCreated == 6` — pool reuse observable,
    count never grows (AC 2).
  - `RenderPositions_MatchViewMath`: at tick 30, each view's position equals
    `ViewMath.EnemyRenderPosition(enemy.Tile, run.Sim.Field.NextStep(enemy.Tile, heartwood.Tile), enemy.Progress, enemy.SpeedTilesPerSec, run.Sim.Alpha)`
    computed from sim state (Alpha ≈ 0 after integer-tick advances; tolerance ±0.01 px).
  - `RunStateSnapshot_ByteIdenticalAroundSyncs` (AC 6): serialize `run.Sim.State` to JSON,
    sync at ticks 1, 30, 160, 309 (spawn + leak ticks), re-serialize → byte-identical.
  - `RepeatedSyncSameTick_NoGrowth`: sync twice at tick 30 → `TotalCreated` stable at 2,
    no new views (per-frame allocation discipline, ARCHITECTURE §7).
- Minimal implementation:
  - `src/Bloomfall.Game/View/EnemyView.cs` — pure sealed class: `Id`, `RenderPosition`
    (`Vector2`), `Node2D? Node` (attached by the node wrapper; null headless).
  - `src/Bloomfall.Game/View/ViewSync.cs` — pure `ViewSync` class (headless-testable core):
    `Dictionary<int, EnemyView>` + `ViewPool<EnemyView>`; `Sync(Run run)`: release views
    whose `Enemy.Id` is no longer in `run.Sim.State.Enemies` (back to pool), acquire for
    new ids, set `RenderPosition` via `ViewMath.EnemyRenderPosition` using
    `run.Sim.Field.NextStep(enemy.Tile, run.Sim.Grid.Heartwood!.Tile)` (same read-only query
    the sim movement uses) and `run.Sim.Alpha`. Plus `ViewSyncNode : Node2D` wrapper:
    owns a `ViewSync`, on first sync of a view creates its `Node2D` once (`AddChild`),
    then sets `Node.Position = RenderPosition` — per-frame path allocates nothing
    (dictionary iteration + position set; `NextStep` allocates nothing).
  - No writes to `RunState`/`MapGrid`/`FlowField`/phase anywhere (ARCHITECTURE §9).
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln` → `dotnet test tests/Bloomfall.Game.Tests` (red→green)
  → `dotnet test tests/Bloomfall.Sim.Tests` (still green).

### Cycle 6: `GridRenderer` — golden map layout from sim state, built once

- Failing test: `tests/Bloomfall.Game.Tests/GridFeatureLayoutTests.cs`:
  `BuildLayout(MapGridLoader.Load(golden heartwood.json))` yields: width 24 / height 16;
  vents `[(vent_north, [12,0]), (vent_east, [23,8])]`; 8 root nodes (Moore ring of [12,8]);
  heartwood `[12,8]`; lane tiles = union of `Grid.Lanes` paths (column 12 y 1–6 +
  row 8 x 22–14 → 15 tiles) — geometry derived from the loaded map, not hardcoded (AC 1).
- Minimal implementation: `src/Bloomfall.Game/View/GridRenderer.cs`:
  - Pure `GridFeatureLayout` record + static `GridRenderer.BuildLayout(MapGrid)` reading
    `Grid.Width/Height/Vents/RootNodes/Heartwood/Lanes`.
  - `GridRenderer : Node2D` with `_Draw` painting, once at setup: 64 px tile quads, subtle
    lane tint from layout, vent/root-node/Heartwood marker quads (placeholder colors;
    production sprites are M1-004). Static grid → built once, no per-frame rebuild.
    Node drawing is build-verified (no editor here); layout logic is the tested part.
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln` →
  `dotnet test tests/Bloomfall.Game.Tests --filter GridFeatureLayoutTests` (red→green).

### Cycle 7: HUD labels + Boot wiring (dataRoot resolution, Camera2D, scene graph in code)

- Failing test: `tests/Bloomfall.Game.Tests/HudLabelTests.cs`:
  - `Labels_InitialRun`: fresh `Run(1234, GoldenDataDir)` →
    `("Sap Level: 100", "Wave: 0", "Tick: 0")` (Wave honest 0 — no WaveDirector until M3-002).
  - `Labels_AfterFirstLeak`: AdvanceTicks 160 → `("Sap Level: 98", "Wave: 0", "Tick: 160")`
    — values read from sim state at runtime (AC 4).
- Minimal implementation:
  - `src/Bloomfall.Game/Ui/Hud.cs`: pure static `HudLabels.Format(sapLevel, wave, tick)`
    → the three label strings; `Hud : CanvasLayer` with three `Label`s and cached last
    sap/wave/tick values — text assigned only when a displayed value changes (no
    per-frame string allocation; caching is wiring, build-verified).
  - `src/Bloomfall.Game/Scenes/Boot.cs` — wiring only:
    - `_Ready`: `string resData = Project.GetResourcePath("res://res/data");` — if
      `File.Exists(Path.Combine(resData, "maps", "heartwood.json"))` pass `dataRoot: resData`
      to `new Run(1234, resData)`, else fall back to `new Run(1234)` (repo-root walk; editor
      before first SyncData). `res://res/data` not `res://data` (SyncData copies `data/` →
      `src/Bloomfall.Game/res/data`; `res://` maps to the project root — AC 5).
    - Build children in code (Boot.tscn untouched — no editor available): `GridRenderer`,
      `ViewSyncNode`, `Hud`, and a `Camera2D` centered on the grid at
      `(24×64/2, 16×64/2) = (768, 512)` px.
    - `_Process(double delta)`: keep `_run.Sim.Advance((float)delta)`, then
      `_viewSync.Sync(_run)` and `_hud.Refresh(_run)`; the view never steps the sim.
  - `src/Bloomfall.Game/project.godot` untouched (unrelated uncommitted tweak on main stays).
- Data changes: none.
- Verify: `dotnet build BLOOMFALL.sln` (node wiring build-verified) →
  `dotnet test tests/Bloomfall.Game.Tests --filter HudLabelTests` (red→green) →
  full `dotnet test tests/Bloomfall.Game.Tests` + `dotnet test tests/Bloomfall.Sim.Tests`.

### Cycle 8: Final verification + SyncData prep

- No new test; integration gate.
- Steps: `dotnet run --project tools/SyncData` (populates `src/Bloomfall.Game/res/data`
  locally so Boot's `res://res/data` path resolves in the deferred editor/export run; the
  synced tree is a derived copy — leave it uncommitted unless the reviewer wants it).
  Then: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests`;
  `dotnet test tests/Bloomfall.Game.Tests` — all green (AC 8).
- Flag for step 6: AC 9 deferred manual editor run (watch the wave march + Sap 100→88 HUD)
  with the `.pck` caveat from the evaluation (exported builds pack `res/`; if
  `Project.GetResourcePath` returns a path `File.ReadAllText` can't see, mark `res/data`
  loose-exported or bridge through `FileAccess.get_file` into a temp dir before `Run`).

## Branch

`sdlc/M0-003-godot-grid-view` (created from `main`; carries only view code, the `Run.cs`
dataRoot change, the new test project + sln entry, and this story's PROGRESS artifacts).
Uncommitted `src/Bloomfall.Game/project.godot` tweak and modified `PROGRESS/` files on main
are left untouched — do not revert or build on them.

## Out of scope for this task

- Production sprites, MultiMesh/instanced-quad tile rendering, 2.5D angled camera (M1-004).
- Organism views, Root Node occupancy visuals beyond static markers (M1-002), projectile
  views / corpse piles (M1-003).
- WaveDirector, wave advancement, Scouting/Tending phases (M3-001/M3-002) — HUD Wave shows
  `RunState.Wave` as-is (0 in M0).
- Full HUD (wallets, Fertility meter, tool belt, sample rack, Feral chips, Tree Mood —
  M7-002), input/GameCommand layer (M3+).
- Soil tint / rot decals / fertility visuals (M2-001+), audio (M7-003).
- `project.godot` changes, `Boot.tscn` edits, `data/` changes, `tools/` code changes,
  `.godot/` cache.

## Risks / fallbacks

1. **GodotSharp in xunit (Cycle 1 probe).** GodotSharp structs (`Vector2`) and pure classes
   work headless; engine-backed node construction (`new Node2D()`, `AddChild`) may require
   runtime init. Pinned mitigation: all testable logic lives in pure types (`ViewMath`,
   `ViewPool`, pure `ViewSync` core, `GridRenderer.BuildLayout`, `HudLabels.Format`);
   node attachment is build-verified + deferred editor run. If `new Node2D()` turns out to
   work under xunit, optionally add a node-attachment test in Cycle 5/7 — not a blocker.
2. **Godot.NET.Sdk project referenced from a Microsoft.NET.Sdk test project.** If the
   transitive reference misbehaves in Cycle 1, fall back to referencing
   `Bloomfall.Sim` directly from the test project and pull GodotSharp via the Game project
   reference only where needed; keep `dotnet test tests/Bloomfall.Game.Tests` green.
3. **RunDataRootTests per-file exception nuance (evaluator note).** Missing `enemies.json`
   and `waves/heartwood.json` throw raw `FileNotFoundException` today (Run.cs lines 45/67),
   not `MapLoadException`. Tests assert the actual per-file behavior; wrapping them would
   exceed the "dataRoot is the only sim change" scope.
4. **`.pck` packing in export builds (evaluator note, deferred AC 9).** Editor runs are fine
   (real directory after SyncData, or repo-root fallback); exported builds pack `res/` by
   default and `Project.GetResourcePath` may return paths `File.Exists`/`File.ReadAllText`
   can't see. Verify during the deferred export run; fixes: loose-export `res/data` in the
   export preset, or bridge files through `FileAccess.get_file` into a temp dir before
   constructing `Run`.
5. **Float-exact pins.** `1f/60f` is not exact (`3.0f × (1f/60f) ≈ 0.050000004`, M0-002
   knowledge note 1); the interpolation pin uses ±0.01 px tolerance (≈ ±1.6e-4 tiles, at
   the approved ±1e-4-tile contract floor), clamp case asserts exact `t == 1`.
6. **Alpha clamp behavior (pinned, not a bug).** `t` clamps at 1 → render position sits at
   the next tile's center along the *current* direction; the visible snap happens when the
   sim crosses the boundary and `NextStep`'s direction changes. Smooth boundary lookahead
   is sprite-pass polish (M1-004).
7. **`RunState.Wave` is 0 in M0.** HUD shows 0 honestly; inventing a wave counter in the
   view would be sim logic in the view layer.
8. **Per-frame allocation discipline.** HUD label text updates only on value change;
   ViewSync's steady-state path (dictionary iteration, `NextStep`, position set) allocates
   nothing; new views allocate one `Node2D` once. Pinned by `RepeatedSyncSameTick_NoGrowth`.