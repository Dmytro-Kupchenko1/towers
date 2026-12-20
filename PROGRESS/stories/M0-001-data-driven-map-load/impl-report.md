# Impl Report — M0-001 Data-Driven Map Load

## Branch

`sdlc/M0-001-data-driven-map-load` (created from `main`). Not committed — step 6 (sdlc-review) commits/pushes/PRs.

## Cycles executed (per approved impl-plan.md)

| # | Scope | RED confirmed | GREEN confirmed | Suite after |
|---|-------|---------------|-----------------|-------------|
| 1 | Golden geometry load, data-driven dims, mutable Blocked, parameterless default | Yes — compile errors CS0103/CS1061 (MapGridLoader/Grid types missing) | Yes — 4/4 filtered pass | 15 passing |
| 2 | json_parse / id_present / grid_present / grid_dims | Yes — 5 failures (no exception thrown / wrong type) | Yes | 20 passing |
| 3 | root_node_count / vent_count / vent_sides | Yes — 5 failures | Yes | 26 passing |
| 4 | heartwood_present / heartwood_bounds / tile_bounds / tile_distinct | Yes — 5 failures | Yes | 31 passing |
| 5 | lane_count / lane_bounds | Yes — 3 failures | Yes | 34 passing |
| 6 | lattice_bounds / lattice_adjacent / lattice_unique | Yes — 3 failures | Yes | 37 passing |

Each cycle: write failing tests first → minimal implementation → filtered tests green → full suite + solution build green. All 16 pinned validation rules implemented with the pinned rule ids and field strings; malformed-file tests inject exactly one defect into the golden map via `MutateGolden` and assert `RuleId` + `Field`.

## Files changed

**New — `src/Bloomfall.Sim/Grid/`:**
- `MapGridLoader.cs` — static `MapGrid Load(string path)`; System.Text.Json parsing; all 16 rules in pinned order (json_parse → id_present → grid_present → grid_dims → heartwood_present → heartwood_bounds → root_node_count → vent_count → vent_sides → tile_bounds → tile_distinct → lane_count → lane_bounds → lattice_bounds → lattice_adjacent → lattice_unique); fail-fast `MapLoadException` with message convention `"{FilePath}: [{RuleId}] {Field} — {detail}"`.
- `MapLoadException.cs` — `sealed class : Exception` carrying `FilePath`, `Field`, `RuleId`.
- `RootNode.cs` — `readonly record struct RootNode(Vec2i Tile)`.
- `Vent.cs` — `enum VentSide { North, East }` + `sealed record Vent(string Id, VentSide Side, Vec2i Tile)`.
- `Heartwood.cs` — `sealed record Heartwood(Vec2i Tile, int SapLevel)`.
- `BranchLattice.cs` — `readonly record struct BranchLatticeSegment(Vec2i A, Vec2i B)`.
- `Lane.cs` — `sealed record Lane(string Id, IReadOnlyList<Vec2i> Path)`.

**Modified:**
- `src/Bloomfall.Sim/Grid/MapGrid.cs` — added `RootNodes`/`Vents`/`Lanes`/`Lattice` (`IReadOnlyList`) and nullable `Heartwood`; new rich 7-arg constructor; kept the parameterless-friendly `MapGrid(int width = 24, int height = 16)` default (empty features, null Heartwood) so `Sim.cs`'s `grid ?? new MapGrid()` is untouched; `IsInside` preserved; `Blocked` remains a mutable get-only `bool[,]`.
- `data/maps/heartwood.json` — replaced count-based skeleton with pinned geometry (below).
- `tests/Bloomfall.Sim.Tests/MapGridLoaderTests.cs` — new; 26 facts/theories covering golden geometry, default ctor, data-driven dims, Blocked mutability, and every rule's malformed case.

**Unchanged (verified):** `Sim.cs`, `Run.cs`, `Vec2i.cs`, all other test files (ArchitectureTests 4, SimTests 4, RngTests 3 = baseline 11 still green).

## Data changes

`data/maps/heartwood.json` now pins the golden geometry: id `heartwood`; grid 24×16; Heartwood tile [12,8] sap_level 100; 8 root_nodes in the ring around the Heartwood ([11,7]…[13,9] minus center); vents `vent_north` [12,0] north and `vent_east` [23,8] east; lanes `lane_north` [12,1]→[12,6] and `lane_east` [22,8]→[14,8]; 12 lattice segments (rows y=2/4/6 at x 11–13, columns x=16/19/22 at y 7–9); `seasons: "fixed"`; `$comment` kept. ArchitectureTests' maps guard (top-level id+grid) stays green.

## Full verification

- `dotnet build BLOOMFALL.sln` — **0 Warning(s), 0 Error(s)**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **Passed! Failed: 0, Passed: 37, Skipped: 0, Total: 37** (baseline 11 + 26 new).
- Architecture guards green: no Godot reference in Bloomfall.Sim, no unseeded `System.Random`, no transcendentals (only `+ − × ÷` and `Math.Abs` used), maps JSON keeps id+grid.

## Deviations

1. Cycle 6 test needed a `(JsonArray)` cast before `.Add` on the mutated lattice array (`JsonNode` has no `Add`) — test-side compile fix, no plan impact.
2. `OrderPair` for lattice dedup uses explicit field comparison instead of the record struct's generated `CompareTo`, which resolved ambiguously against `MemoryExtensions.CompareTo(ReadOnlySpan<char>, …)`; same semantics, deterministic.
3. `vent_sides` failure when both vents share a side reports at `vents[1].side` (the duplicated index), matching the pinned test expectations.

## Open issues

- None blocking. Lattice grow/prune logic, flow-field marching, and wave referential use of vent/lane ids are later milestones (M0-002+), as planned.
- `PROGRESS/INDEX.md` and the untracked `PROGRESS/stories/*` dirs carried over from `main` remain uncommitted — left for step 6 to stage as appropriate.