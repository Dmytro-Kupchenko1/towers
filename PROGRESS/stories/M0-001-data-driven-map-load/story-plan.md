# Story Plan: M0-001-data-driven-map-load

## Restated story

As a developer, I want `MapGrid` loaded from `data/maps/heartwood.json` with schema and
referential validation, so all map geometry (grid size, Root Nodes, Vents, Heartwood,
branch lattice) is data-driven and malformed content fails fast with a clear, named error.

Today `MapGrid` (`src/Bloomfall.Sim/Grid/MapGrid.cs`) is a hardcoded 24×16 with only
`Width`/`Height`/`Blocked` — no Root Nodes, Vents, Heartwood, or lattice — and
`data/maps/heartwood.json` is a skeleton (counts only, no positions). This story populates
the JSON with concrete tile geometry, adds a validating loader into `Bloomfall.Sim/Grid/`,
and covers both with tests. It is M0 plumbing (ARCHITECTURE §8): no GDD numbers are
introduced or changed.

## Acceptance criteria

1. **Golden data file.** `data/maps/heartwood.json` is populated with concrete tile
   geometry, keeping top-level `id` and `grid` keys (required by
   `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape`):
   - `grid`: `{ "width": 24, "height": 16 }` (24×16 per ARCHITECTURE §3.2 / current
     `MapGrid` default — the GDD does not state grid dimensions).
   - `heartwood`: `{ "tile": [12, 8], "sap_level": 100 }` — tile is the trunk center;
     `sap_level: 100` matches GDD Appendix B starting state (verified in
     CONSISTENCY_AUDIT's ledger; no new number).
   - `root_nodes`: exactly 8 tiles forming one ring around the Heartwood tile — the 8
     neighbors of [12,8]: `[11,7],[12,7],[13,7],[11,8],[13,8],[11,9],[12,9],[13,9]`
     (GDD Appendix B: "one ring of 8 Root Nodes around the trunk").
   - `vents`: exactly 2 — `{ "id": "vent_north", "side": "north", "tile": [12, 0] }` and
     `{ "id": "vent_east", "side": "east", "tile": [23, 8] }` (Appendix B: North + East).
   - `lanes`: exactly 2 open lanes converging on the Heartwood ring —
     `lane_north`: path `[[12,1],[12,2],[12,3],[12,4],[12,5],[12,6]]` (from vent_north
     down column 12 to the ring); `lane_east`: path `[[22,8],[21,8],[20,8],[19,8],[18,8],
     [17,8],[16,8],[15,8],[14,8]]` (from vent_east west along row 8 to the ring).
   - `lattice`: 12 candidate branch-wall segments (endpoints are orthogonally adjacent
     tiles), as chokepoints across each lane:
     - North lane (row-crossings at y = 2, 4, 6): `[11,2]–[12,2]`, `[12,2]–[13,2]`,
       `[11,4]–[12,4]`, `[12,4]–[13,4]`, `[11,6]–[12,6]`, `[12,6]–[13,6]`.
     - East lane (column-crossings at x = 16, 19, 22): `[16,7]–[16,8]`, `[16,8]–[16,9]`,
       `[19,7]–[19,8]`, `[19,8]–[19,9]`, `[22,7]–[22,8]`, `[22,8]–[22,9]`.
   - `seasons`: `"fixed"` (Appendix B: Eternal Summer, no season turns).
2. **Loader.** A loader in `src/Bloomfall.Sim/Grid/` (e.g. `MapGridLoader.Load(path)`
   plus small types per ARCHITECTURE §2 layout — `RootNode.cs`, `Vent.cs`,
   `Heartwood.cs`, `BranchLattice.cs`) parses the file into a `MapGrid` that exposes:
   `Width`/`Height`, Root Node tiles, Vent tiles with their side, the Heartwood tile
   (with Sap Level), and the candidate lattice segments. `Blocked` remains a mutable
   `bool[,]` (branch/Maw mutability contract — this story adds no grow/prune or Maw logic).
3. **Fail-fast error contract.** A `MapLoadException` (in `Bloomfall.Sim/Grid/`) carrying
   the **file path** being loaded, the **offending field/JSON key** (e.g. `root_nodes[3]`),
   a short **rule id** (e.g. `root_node_count`), and a message combining all three.
   Validation rules enforced at load time:
   - File parses as a JSON object; malformed JSON → `MapLoadException` with file path.
   - Top-level `id` (string) and `grid` (object with positive-int `width`/`height`) present.
   - Exactly 8 Root Nodes (`root_node_count`).
   - Exactly 2 vents, one `side: "north"` and one `side: "east"` (`vent_count`, `vent_sides`).
   - Heartwood tile present and inside the grid (`heartwood_present`, `heartwood_bounds`).
   - All feature tiles (Heartwood, Root Nodes, vents) inside bounds
     (`0 ≤ x < width`, `0 ≤ y < height`) and pairwise distinct — no two features share a
     tile (`tile_bounds`, `tile_distinct`).
   - Exactly 2 lanes; every lane path tile inside bounds (`lane_count`, `lane_bounds`).
   - Every lattice segment: both endpoints inside bounds, endpoints orthogonally adjacent,
     no duplicate segments (`lattice_bounds`, `lattice_adjacent`, `lattice_unique`).
4. **Golden-file test.** A test loads the committed `data/maps/heartwood.json` and asserts
   the exact pinned geometry from AC 1 (24×16; Heartwood [12,8] with sap_level 100; the 8
   ring coordinates; vent tiles and sides; both lane paths; all 12 lattice segments).
5. **Malformed-input tests.** For each validation rule in AC 3, a test feeds a malformed
   map (bad JSON; missing `id`/`grid`; 7 or 9 Root Nodes; one vent or wrong sides;
   out-of-bounds/duplicate feature tile; non-adjacent or out-of-bounds lattice segment) and
   asserts a `MapLoadException` whose file path, offending field, and rule id identify the
   problem.
6. **Boundaries.** Zero Godot references in new/changed `Bloomfall.Sim` code; net8.0;
   existing `ArchitectureTests` guards (no unseeded `Random`, no transcendentals, data-file
   shape) still pass; `dotnet test tests/Bloomfall.Sim.Tests` is green.

## Scope

**IN:**
- Populate `data/maps/heartwood.json` with the concrete positions pinned in AC 1 (grid,
  8-Root-Node ring, 2 vents N+E, Heartwood tile, 2 lanes, 12 candidate lattice segments).
- Map loader + `MapGrid` extension in `src/Bloomfall.Sim/Grid/` exposing Root Nodes,
  Vents, Heartwood, lattice; `Blocked` mutability contract preserved.
- Schema + referential validation with the `MapLoadException` error contract (AC 3).
- Tests: golden-file load, malformed-JSON and per-rule failure tests (AC 4–5).

**OUT:**
- Branch grow/prune logic (M1/M3 — lattice is data-only here).
- Maw blocking logic (only the `Blocked` mutability contract is in scope).
- z-axis / The Crown (ARCHITECTURE §3.2: design for z, implement flat).
- Other maps (Fogmire Roots etc.), vent-open-per-wave scheduling (M3, Appendix B wave table).
- Flow field / pathing (M0 later story), `RunState` serialization changes.

## Touchpoints

- `data/maps/heartwood.json` — restructured with concrete positions (keeps `id`/`grid`).
- `src/Bloomfall.Sim/Grid/` — `MapGrid.cs` extended; new `MapGridLoader.cs` (+ `MapLoadException`,
  and `RootNode.cs`/`Vent.cs`/`Heartwood.cs`/`BranchLattice.cs` per ARCHITECTURE §2 layout,
  however the implementer splits them within `Grid/`).
- `src/Bloomfall.Sim/Core/Sim.cs` — only if wiring the loader into construction; the
  existing default `new MapGrid()` must keep working or call sites update deliberately.
- `tests/Bloomfall.Sim.Tests/` — new `MapGridLoaderTests.cs`.
- No changes to `data/` numbers elsewhere, `Bloomfall.Game`, or docs.

## Dependencies & constraints

- **depends-on:** `[]` — no story dependencies; ordering is the orchestrator's job.
- **GDD Appendix B** (not §5 — §5 is the Worldbark): one ring of 8 Root Nodes around the
  trunk, two open lanes converging on the Heartwood, North + East vents, Eternal Summer
  fixed, Heartwood 100 Sap Level starting state.
- **Grid size 24×16** comes from ARCHITECTURE §3.2 ("small"), the current `MapGrid`
  default, and `data/maps/heartwood.json` — the GDD states no dimensions.
- **ARCHITECTURE §2:** canonical data in `data/` (not C#); `Grid/` folder layout; sim loads
  the same files the game loads.
- **ARCHITECTURE §3.2:** map model — Root Nodes fixed build platforms; lattice = candidate
  wall segments; vents = spawn points; Heartwood = flow-field goal + Sap Level owner.
  "Design for z, implement flat."
- **ARCHITECTURE §8 (M0):** this is M0 skeleton work; M0's exit (Cinderlings walk North
  vent → Heartwood) builds on it.
- **ARCHITECTURE §9:** data-drift mitigation — validate every data file at load time,
  fail fast with a clear error. This story implements that for maps.
- **CONSISTENCY_AUDIT:** `sap_level: 100` starting state is verified-consistent (Appendix B
  ↔ §7); no map-grid entry exists, so no contradiction to resolve. No GDD numbers changed.
- **Determinism (AGENTS.md / ARCHITECTURE §3.14):** map loading is pure data parsing — no
  `Rng` streams, no `System.Random`; guarded by `ArchitectureTests.SimSource_UsesNoUnseededSystemRandom`.
- **RunState serializability (ARCHITECTURE §5):** loader output must stay plain data so
  `MapGrid` remains serializable for checkpoints/replays.
- **Existing guards:** `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape` requires
  every `data/maps/*.json` to keep top-level `id` and `grid`; source-scanning guards strip
  XML comments (knowledge 2026-12-backlog-001) — don't regress either.

## Risks & open questions

- **Golden coordinates are authored, not GDD-pinned.** The GDD/ARCHITECTURE specify the
  topology (ring of 8, two converging lanes, N+E vents) but no tile coordinates; AC 1 pins
  them explicitly to remove implementer drift. If a later story needs different geometry,
  it changes the golden file and its test together.
- **Schema restructuring risk:** replacing the count-based skeleton (`root_nodes: 8`,
  `vents: ["vent_a","vent_b"]`) with position arrays changes the file's shape; the
  `id`/`grid` top-level keys and the `seasons: "fixed"` marker must survive, or
  `ArchitectureTests` fails.
- **Sim default constructor:** `Sim.cs` does `grid ?? new MapGrid()`. Keep the parameterless
  constructor working (24×16, empty features) or update call sites deliberately — do not
  silently break M0 flow-field work that may construct `MapGrid` directly.
- **Lattice semantics:** segments are candidate walls only; no grow/prune cost, occupancy,
  or flow-field interaction is asserted here. Downstream stories own that.
- **Step 6 PR flow:** no git remote is configured (knowledge 2026-12-backlog-001), so the
  PR cannot be opened until one is added — not a blocker for this plan.
- **Open question (non-blocking):** whether `data/waves/heartwood.json` will reference vent
  ids (`vent_north`/`vent_east`) — pinning these ids now gives M3 a stable referential key.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Sim.Tests` (xunit, no Godot).
- **New suite:** `MapGridLoaderTests.cs`:
  - `GoldenFile_LoadsPinnedGeometry` — locate `data/maps/heartwood.json` via the existing
    repo-root walk-up pattern (`ArchitectureTests.RepoRoot()`), load it, assert every pinned
    value from AC 1 (grid 24×16, Heartwood [12,8]/100, exact 8 ring tiles, vent tiles +
    sides, both lane paths, all 12 lattice segments, `Blocked` mutable).
  - One `[Theory]`/fact per validation rule in AC 3 using malformed temp JSON (write to a
    temp file, load by path): assert `MapLoadException` and that its file path, offending
    field, and rule id match the injected defect; malformed JSON asserts fail-fast with the
    file path.
- **Existing suites untouched:** `ArchitectureTests` (shape + boundary guards), `SimTests`,
  `RngTests` must stay green — run `dotnet test tests/Bloomfall.Sim.Tests` as the verification
  command, plus `dotnet build BLOOMFALL.sln`.
- **No manual checks required** — everything is verifiable by `dotnet test`.