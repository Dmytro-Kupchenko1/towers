# Implementation Plan: M0-001-data-driven-map-load

Grounded in: `story.md`, `story-plan.md` (APPROVED), `story-evaluation.md` (APPROVED, one
non-blocking nit), `src/Bloomfall.Sim/Grid/MapGrid.cs`, `src/Bloomfall.Sim/Core/Sim.cs`,
`src/Bloomfall.Sim/Core/Vec2i.cs`, `src/Bloomfall.Sim/Run.cs`,
`data/maps/heartwood.json`, `tests/Bloomfall.Sim.Tests/{ArchitectureTests,SimTests,RngTests}.cs`,
`BLOOMFALL.sln`, ARCHITECTURE §2/§3.2, knowledge `2026-12-backlog-001`.

Baseline verified before planning: `dotnet build BLOOMFALL.sln` → 0 warnings / 0 errors;
`dotnet test tests/Bloomfall.Sim.Tests` → 11 passed, 0 failed. The suite must stay green
after every cycle.

## Pinned target: `data/maps/heartwood.json`

Restructure the count-based skeleton into concrete positions. Keep top-level `id` and `grid`
(mechanically enforced by `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape` for
`maps/*.json`); keep `seasons: "fixed"` for semantic correctness (Appendix B Eternal Summer —
the mechanical guard does **not** require it, per the evaluation nit). Vent ids
`vent_north`/`vent_east` are pinned verbatim for M3 `data/waves/heartwood.json` referential
stability. Tiles are `[x, y]` arrays.

```json
{
  "$comment": "Heartwood MVP map (ARCHITECTURE §3.2, GDD Appendix B). Flat; designed for optional z-axis (The Crown).",
  "id": "heartwood",
  "grid": { "width": 24, "height": 16 },
  "heartwood": { "tile": [12, 8], "sap_level": 100 },
  "root_nodes": [
    [11, 7], [12, 7], [13, 7],
    [11, 8],          [13, 8],
    [11, 9], [12, 9], [13, 9]
  ],
  "vents": [
    { "id": "vent_north", "side": "north", "tile": [12, 0] },
    { "id": "vent_east",  "side": "east",  "tile": [23, 8] }
  ],
  "lanes": [
    { "id": "lane_north", "path": [[12,1],[12,2],[12,3],[12,4],[12,5],[12,6]] },
    { "id": "lane_east",  "path": [[22,8],[21,8],[20,8],[19,8],[18,8],[17,8],[16,8],[15,8],[14,8]] }
  ],
  "lattice": [
    [[11,2],[12,2]], [[12,2],[13,2]],
    [[11,4],[12,4]], [[12,4],[13,4]],
    [[11,6],[12,6]], [[12,6],[13,6]],
    [[16,7],[16,8]], [[16,8],[16,9]],
    [[19,7],[19,8]], [[19,8],[19,9]],
    [[22,7],[22,8]], [[22,8],[22,9]]
  ],
  "seasons": "fixed"
}
```

Topology (verified in-bounds for 24×16, x∈[0,23], y∈[0,15]): Heartwood [12,8]; the 8
`root_nodes` are exactly the Moore-neighbours of [12,8]; `vent_north` [12,0] (north edge,
column 12) and `vent_east` [23,8] (east edge, row 8); `lane_north` descends column 12 to ring
node [12,7], `lane_east` runs west along row 8 to ring node [13,8]; the 12 lattice segments
are orthogonal pairs (Δ=1 on one axis) acting as lane chokepoints at y=2,4,6 (north) and
x=16,19,22 (east). No feature tile collides with another.

## New / changed files

**`src/Bloomfall.Sim/Grid/` (ARCHITECTURE §2 layout):**

- `RootNode.cs` — `public readonly record struct RootNode(Vec2i Tile);`
- `Vent.cs` — `public enum VentSide { North, East }` and
  `public sealed record Vent(string Id, VentSide Side, Vec2i Tile);`
- `Heartwood.cs` — `public sealed record Heartwood(Vec2i Tile, int SapLevel);`
- `BranchLattice.cs` — `public readonly record struct BranchLatticeSegment(Vec2i A, Vec2i B);`
- `Lane.cs` — `public sealed record Lane(string Id, IReadOnlyList<Vec2i> Path);`
  (addition beyond the §2 file list — allowed, story-plan permits the implementer to split
  types within `Grid/`; lanes need an id + path to be assertable and M3-referable.)
- `MapLoadException.cs` — `public sealed class MapLoadException : Exception` with
  `string FilePath`, `string Field`, `string RuleId`; constructor
  `(string filePath, string field, string ruleId, string message) : base(message)`.
  Message convention: `"{FilePath}: [{RuleId}] {Field} — {detail}"`. Tests assert the three
  properties, not the message text.
- `MapGridLoader.cs` — `public static MapGrid Load(string path)` (pure parsing, no Rng, no
  transcendentals; `System.Text.Json` is BCL in net8.0, no package reference, no Godot).
- `MapGrid.cs` — extended (below). `IsInside(Vec2i)` unchanged.

**`src/Bloomfall.Sim/Grid/MapGrid.cs` extension** — keep the parameterless-default contract
(`Sim.cs` does `grid ?? new MapGrid()`); add feature exposure + a rich constructor:

```csharp
public int Width { get; }
public int Height { get; }
public bool[,] Blocked { get; }                       // mutable wall set (branches/Maws)
public IReadOnlyList<RootNode> RootNodes { get; }
public IReadOnlyList<Vent> Vents { get; }
public IReadOnlyList<Lane> Lanes { get; }
public Heartwood? Heartwood { get; }                  // null on the empty default map
public IReadOnlyList<BranchLatticeSegment> Lattice { get; }

public MapGrid(int width = 24, int height = 16)
    : this(width, height, Array.Empty<RootNode>(), Array.Empty<Vent>(),
           Array.Empty<Lane>(), null, Array.Empty<BranchLatticeSegment>()) { }

public MapGrid(int width, int height, IReadOnlyList<RootNode> rootNodes,
               IReadOnlyList<Vent> vents, IReadOnlyList<Lane> lanes,
               Heartwood? heartwood, IReadOnlyList<BranchLatticeSegment> lattice) { /* set all + Blocked */ }
```

Overloads are unambiguous: `new MapGrid()` / `new MapGrid(24,16)` bind the 1–2-arg ctor;
`new MapGrid(w,h,rn,v,l,hw,lat)` binds the 7-arg ctor. `Sim.cs` and `Run.cs` are **not**
changed (no wiring of the loader into `Sim`/`Run` in this story — the loader is exercised
directly by tests; wiring is a later M0 story). This keeps `SimTests` green.

**`tests/Bloomfall.Sim.Tests/MapGridLoaderTests.cs` (new suite):**

- Private `RepoRoot()` mirroring `ArchitectureTests.RepoRoot()` (walk up from
  `AppContext.BaseDirectory` to the dir containing `BLOOMFALL.sln`) — the required
  repo-root walk-up pattern for locating `data/maps/heartwood.json`.
- Helper `GoldenPath => Path.Combine(RepoRoot(), "data", "maps", "heartwood.json")`.
- Helper `MutateGolden(Action<JsonNode> mutate)`: parse the golden file with `JsonNode.Parse`,
  apply the mutation, write to a fresh temp file (`Path.GetTempPath()` + unique name), return
  the path. Used by every malformed-input test so each injects exactly one defect into an
  otherwise-valid map.
- Helper `WriteTemp(string json)` for inline temp maps (e.g. the data-driven-dims test).

## Validation rules (rule id → offending field → trigger)

Loader validates in this order; each rule id is asserted by its malformed test. Field strings
are pinned so tests and implementation agree.

| Rule id | Field (example) | Trigger |
|---|---|---|
| `json_parse` | `$` | File is not valid JSON, or root is not a JSON object. `FilePath` set; wraps the `JsonException`. |
| `id_present` | `id` | Top-level `id` missing or not a string. |
| `grid_present` | `grid` | Top-level `grid` missing or not an object. |
| `grid_dims` | `grid.width` / `grid.height` | `width`/`height` missing, not an int, or ≤ 0. |
| `heartwood_present` | `heartwood` | `heartwood` missing, or missing `tile`/`sap_level`. |
| `heartwood_bounds` | `heartwood.tile` | Heartwood tile outside `0 ≤ x < width`, `0 ≤ y < height`. |
| `root_node_count` | `root_nodes` | `root_nodes` count ≠ 8. |
| `vent_count` | `vents` | `vents` count ≠ 2. |
| `vent_sides` | `vents[i].side` | The two vent sides are not exactly `{north, east}` (or an unrecognised side string). |
| `tile_bounds` | `root_nodes[i]` / `vents[i].tile` | A Root Node or Vent tile out of bounds. |
| `tile_distinct` | `root_nodes[i]` | A feature tile (Heartwood, Root Nodes, Vents) duplicates an earlier feature tile. Process order: heartwood → root_nodes → vents; report the first tile that collides. |
| `lane_count` | `lanes` | `lanes` count ≠ 2. |
| `lane_bounds` | `lanes[i].path[j]` | A lane path tile out of bounds. |
| `lattice_bounds` | `lattice[i]` | A lattice segment endpoint out of bounds. |
| `lattice_adjacent` | `lattice[i]` | Segment endpoints not orthogonally adjacent (`\|A.X-B.X\| + \|A.Y-B.Y\| ≠ 1`; `Math.Abs` is allowed). |
| `lattice_unique` | `lattice[i]` | Duplicate segment (same unordered endpoint pair). Normalise each segment to a lexicographically-ordered pair and reject repeats. |

`MapLoadException` carries `FilePath` = the path passed to `Load`, `Field`, and `RuleId` per
the table. Malformed-JSON sets `Field = "$"`, `RuleId = "json_parse"`.

## Criterion → test map

| AC | Test(s) |
|---|---|
| AC 1 golden data file (pinned geometry) | `GoldenFile_LoadsPinnedGeometry`, `LoadsGridSizeFromJson`; plus existing `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape` (id/grid survive). |
| AC 2 loader + MapGrid exposure (RootNodes, Vents+side, Heartwood+sap, lattice, lanes, mutable `Blocked`) | `GoldenFile_LoadsPinnedGeometry`, `Blocked_WallSet_IsMutable`. |
| AC 3 fail-fast error contract (`MapLoadException` + path/field/rule) | One malformed test per rule in the table (Cycles 2–6). |
| AC 4 golden-file test | `GoldenFile_LoadsPinnedGeometry`. |
| AC 5 malformed-input tests | `MalformedJson_*`, `MissingId_*`, `MissingGrid_*`, `GridDims_*`, `RootNodeCount_*`, `VentCount_*`, `VentSides_*`, `HeartwoodMissing_*`, `HeartwoodOutOfBounds_*`, `FeatureTileOutOfBounds_*`, `DuplicateFeatureTiles_*`, `LaneCount_*`, `LanePathOutOfBounds_*`, `LatticeEndpointOutOfBounds_*`, `LatticeNotAdjacent_*`, `LatticeDuplicate_*`. |
| AC 6 boundaries (zero Godot, net8.0, guards green) | Existing `ArchitectureTests` guards (`SimProject_HasZeroGodotReferences`, `SimSource_UsesNoUnseededSystemRandom`, `SimSource_UsesNoTranscendentals`, `DataFiles_ParseAndKeepExpectedShape`) run every cycle; `DefaultMapGrid_Parameterless_StillEmpty` regression; full `dotnet test` green each cycle. |

## TDD cycles

Each cycle: write the failing test(s) → confirm red → minimal implementation → confirm green →
run the full suite. Cycles are ordered so the suite is green between them.

### Cycle 1: MapGrid feature model + golden-file load (happy path)

- **Failing tests** (`tests/Bloomfall.Sim.Tests/MapGridLoaderTests.cs`, new file — red because
  `MapGridLoader`, the new `MapGrid` members, and the Grid types do not exist yet):
  - `GoldenFile_LoadsPinnedGeometry` — locate `data/maps/heartwood.json` via `RepoRoot()`,
    `MapGridLoader.Load(path)`; assert `Width==24`, `Height==16`, `Heartwood.Tile==(12,8)` &
    `Heartwood.SapLevel==100`, the exact 8 `RootNodes` tiles, `Vents` = vent_north [12,0]/North
    and vent_east [23,8]/East, `Lanes` = lane_north path [12,1]..[12,6] and lane_east path
    [22,8]..[14,8], all 12 `Lattice` segments, and `Blocked` mutability.
  - `DefaultMapGrid_Parameterless_StillEmpty` — `new MapGrid()` → `Width==24`, `Height==16`,
    `Blocked` non-null, empty `RootNodes`/`Vents`/`Lanes`/`Lattice`, `Heartwood` null
    (regression for `Sim.cs`'s `grid ?? new MapGrid()`).
  - `LoadsGridSizeFromJson` — write a temp 10×8 map (8 root nodes around [5,4], 2 vents N+E,
    2 lanes, heartwood [5,4], one lattice segment); assert `Width==10`, `Height==8` (dims come
    from JSON, not hardcoded).
  - `Blocked_WallSet_IsMutable` — `grid.Blocked[5,5] = true; Assert.True(grid.Blocked[5,5]);`.
- **Minimal implementation:**
  - Rewrite `data/maps/heartwood.json` to the pinned target above.
  - Add `src/Bloomfall.Sim/Grid/`: `RootNode.cs`, `Vent.cs` (+`VentSide`), `Heartwood.cs`,
    `BranchLattice.cs`, `Lane.cs`, `MapLoadException.cs`, `MapGridLoader.cs`; extend
    `MapGrid.cs` (properties + rich ctor + chained default ctor).
  - `MapGridLoader.Load` (Cycle-1 slice): read file, `JsonDocument.Parse` (raw — no wrapping
    yet), read `id` (string) and `grid` (width/height ints), parse `heartwood`, `root_nodes`,
    `vents`, `lanes`, `lattice` into the types, construct and return `MapGrid`. No count/side/
    bounds/distinct/lattice validation yet.
- **Data changes:** `data/maps/heartwood.json` restructured (keeps `id`/`grid`, adds `seasons`).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~MapGridLoaderTests"`
  → red (compile/type errors) → green; then `dotnet test tests/Bloomfall.Sim.Tests` (full suite
  green, incl. `ArchitectureTests`/`SimTests`/`RngTests`); `dotnet build BLOOMFALL.sln`.

### Cycle 2: malformed JSON + id/grid rules

- **Failing tests:**
  - `MalformedJson_ThrowsJsonParse` — write `{ "id": "heartwood", ` (truncated) to a temp file;
    assert `MapLoadException` with `FilePath` == temp path, `RuleId=="json_parse"`, `Field=="$"`.
  - `MissingId_Throws` — `MutateGolden(n => n["id"] = null)` (remove `id`); assert
    `RuleId=="id_present"`, `Field=="id"`.
  - `MissingGrid_Throws` — remove `grid`; assert `RuleId=="grid_present"`, `Field=="grid"`.
  - `GridDims_NotPositive_Throws` — set `grid.width = 0`; assert `RuleId=="grid_dims"`,
    `Field=="grid.width"` (also a case with `grid.height = -3` → `Field=="grid.height"`).
- **Minimal implementation:** in `MapGridLoader.Load`, wrap `JsonDocument.Parse` in try/catch →
  `MapLoadException(path, "$", "json_parse", ...)`; reject non-object root; add `id_present`,
  `grid_present`, `grid_dims` (positive-int width/height) checks.
- **Verify:** `dotnet test ... --filter "FullyQualifiedName~MapGridLoaderTests"` red → green;
  full suite green; `dotnet build BLOOMFALL.sln`.

### Cycle 3: Root Node / Vent count + side rules

- **Failing tests:**
  - `RootNodeCount_Wrong_Throws` — `[Theory]` removing one root node (7) and adding one (9) via
    `MutateGolden`; assert `RuleId=="root_node_count"`, `Field=="root_nodes"`.
  - `VentCount_Wrong_Throws` — `[Theory]` 1 vent and 3 vents; assert `RuleId=="vent_count"`,
    `Field=="vents"`.
  - `VentSides_Wrong_Throws` — change `vent_east.side` to `"south"` (or make both `"north"`);
    assert `RuleId=="vent_sides"`, `Field=="vents[1].side"`.
- **Minimal implementation:** add `root_node_count` (==8), `vent_count` (==2), `vent_sides`
  (sides must be exactly `{North, East}`; unrecognised side string → `vent_sides`).
- **Verify:** filtered red → green; full suite green; build.

### Cycle 4: Heartwood present/bounds + feature tile bounds/distinct

- **Failing tests:**
  - `HeartwoodMissing_Throws` — remove `heartwood`; assert `RuleId=="heartwood_present"`,
    `Field=="heartwood"`.
  - `HeartwoodOutOfBounds_Throws` — set `heartwood.tile = [24, 8]`; assert
    `RuleId=="heartwood_bounds"`, `Field=="heartwood.tile"`.
  - `FeatureTileOutOfBounds_Throws` — `[Theory]` set `root_nodes[0] = [24, 0]` →
    `RuleId=="tile_bounds"`, `Field=="root_nodes[0]"`; set `vents[0].tile = [0, 16]` →
    `Field=="vents[0].tile"`.
  - `DuplicateFeatureTiles_Throws` — set `root_nodes[0] = [12, 8]` (== Heartwood tile); assert
    `RuleId=="tile_distinct"`, `Field=="root_nodes[0]"`.
- **Minimal implementation:** add `heartwood_present`, `heartwood_bounds`, `tile_bounds`
  (Root Nodes + Vents), `tile_distinct` (Heartwood → root_nodes → vents order, first collision).
- **Verify:** filtered red → green; full suite green; build.

### Cycle 5: lane rules

- **Failing tests:**
  - `LaneCount_Wrong_Throws` — `[Theory]` 1 lane and 3 lanes; assert `RuleId=="lane_count"`,
    `Field=="lanes"`.
  - `LanePathOutOfBounds_Throws` — set `lanes[0].path` last tile to `[12, 16]`; assert
    `RuleId=="lane_bounds"`, `Field=="lanes[0].path[5]"`.
- **Minimal implementation:** add `lane_count` (==2), `lane_bounds` (every path tile in bounds).
- **Verify:** filtered red → green; full suite green; build.

### Cycle 6: lattice rules

- **Failing tests:**
  - `LatticeEndpointOutOfBounds_Throws` — set `lattice[0] = [[24, 2], [25, 2]]`; assert
    `RuleId=="lattice_bounds"`, `Field=="lattice[0]"`.
  - `LatticeNotAdjacent_Throws` — set `lattice[0] = [[0, 0], [5, 5]]`; assert
    `RuleId=="lattice_adjacent"`, `Field=="lattice[0]"`.
  - `LatticeDuplicate_Throws` — append a copy of `lattice[0]`; assert
    `RuleId=="lattice_unique"`, `Field=="lattice[12]"` (the duplicate index).
- **Minimal implementation:** add `lattice_bounds` (both endpoints in bounds),
  `lattice_adjacent` (Manhattan distance == 1), `lattice_unique` (no repeated unordered
  endpoint pair).
- **Verify:** filtered red → green; full suite green; build. Final full run:
  `dotnet build BLOOMFALL.sln` and `dotnet test tests/Bloomfall.Sim.Tests` both green, including
  all `ArchitectureTests` guards (AC 6).

## Branch

`sdlc/M0-001-data-driven-map-load` (created by the implementer; step 6 commits/PRs on it).
No git remote is configured (knowledge `2026-12-backlog-001`) — the story stays local-only
until a remote is added; not a blocker here.

## Out of scope for this task

- Branch grow/prune logic (M1/M3) — lattice is data-only here; no Sap cost/occupancy.
- Maw blocking logic — only the `Blocked` mutability contract is in scope.
- z-axis / The Crown (ARCHITECTURE §3.2: design for z, implement flat).
- Other maps (Fogmire Roots etc.), vent-open-per-wave scheduling (M3, Appendix B wave table).
- Flow field / pathing (M0 later story), `RunState` serialization changes.
- Wiring `MapGridLoader` into `Sim`/`Run`/`Boot` (kept unchanged so `SimTests` stay green).
- `data/` numbers elsewhere, `Bloomfall.Game`, and docs.

## Risks / fallbacks

- **Golden coordinates are authored, not GDD-pinned.** GDD/ARCHITECTURE fix the topology
  (ring of 8, two converging lanes, N+E vents) but no tile coords; the plan pins them
  explicitly. If a later story needs different geometry, change the golden file and its test
  together.
- **Schema restructuring:** replacing the count-based skeleton changes the file's shape. The
  mechanical guard only requires top-level `id` + `grid` for `maps/*.json` (evaluation nit);
  keep `seasons: "fixed"` anyway for semantic correctness. Do not regress
  `DataFiles_ParseAndKeepExpectedShape`.
- **Default constructor:** `Sim.cs` does `grid ?? new MapGrid()`. The parameterless/2-arg ctor
  must keep working (empty features, null Heartwood); `SimTests`/`Run` rely on it. Do not change
  `Sim.cs`/`Run.cs` in this story.
- **Validation order:** each malformed test injects exactly one defect into an otherwise-valid
  golden map, so only the intended rule fires. Keep the rule order in the table so count/side
  rules run before bounds/distinct for their arrays; if a test hits an unexpected rule, adjust
  the order, not the assertion.
- **Determinism/guards:** loader is pure parsing — no `Rng`, no `System.Random`, no
  transcendentals (`Math.Abs` allowed). `ArchitectureTests` source-scanning guards strip XML
  comments (knowledge `2026-12-backlog-001`); don't add text that trips them.
- **Lattice uniqueness semantics:** duplicate = same unordered endpoint pair. The golden file's
  segments share endpoints (e.g. [12,2]) but are distinct pairs; normalise to an ordered pair
  before dedup so shared-endpoint-but-distinct segments are not false duplicates.
- **`Blocked` mutability:** the property is get-only but returns a mutable `bool[,]`; assert
  mutability by writing an element, not by reassigning the property.
- **Step 6 PR flow:** no git remote → PR cannot be opened until one is added; local-only.