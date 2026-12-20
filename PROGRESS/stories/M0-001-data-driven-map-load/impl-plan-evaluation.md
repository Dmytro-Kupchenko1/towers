# Implementation Plan Evaluation: M0-001-data-driven-map-load

## Verdict: APPROVED

Evaluated `impl-plan.md` against `story.md`, `story-plan.md` (APPROVED),
`story-evaluation.md` (APPROVED, one non-blocking nit), and the actual repo:
`src/Bloomfall.Sim/Grid/MapGrid.cs`, `src/Bloomfall.Sim/Core/Sim.cs`,
`src/Bloomfall.Sim/Core/Vec2i.cs`, `src/Bloomfall.Sim/Run.cs`,
`src/Bloomfall.Sim/Bloomfall.Sim.csproj`, `data/maps/heartwood.json`,
`tests/Bloomfall.Sim.Tests/{ArchitectureTests,SimTests,RngTests}.cs`,
`BLOOMFALL.sln` (existence), ARCHITECTURE §2/§3.2, GDD Appendix B, knowledge
`2026-12-backlog-001`.

## Checklist results

1. **Coverage — PASS.** Every approved AC maps to ≥1 test cycle:
   AC 1 → `GoldenFile_LoadsPinnedGeometry` + `LoadsGridSizeFromJson` (Cycle 1);
   AC 2 → Cycle 1 exposure/mutability tests; AC 3 → one malformed test per rule
   (Cycles 2–6, all 16 rules in the table covered: json_parse, id_present,
   grid_present, grid_dims, heartwood_present, heartwood_bounds, root_node_count,
   vent_count, vent_sides, tile_bounds, tile_distinct, lane_count, lane_bounds,
   lattice_bounds, lattice_adjacent, lattice_unique); AC 4 → golden test;
   AC 5 → the per-rule malformed suite; AC 6 → existing `ArchitectureTests` guards
   + `DefaultMapGrid_Parameterless_StillEmpty` regression + full suite each cycle.

2. **TDD ordering — PASS.** Each cycle states failing tests first, then minimal
   implementation, then red→green→full-suite. Cycle 1's red is a compile error
   (new types/loader don't exist yet) — legitimate red. Cycles 2–6 add validation
   that the golden map already satisfies, so the golden test stays green between
   cycles; verification order (filtered red→green, then full suite) keeps the
   suite green at every boundary.

3. **Realism — PASS.** All referenced existing files verified present
   (`MapGrid.cs`, `Sim.cs`, `Vec2i.cs`, `Run.cs`, `heartwood.json`, the three test
   suites, both csprojs). New files (`Grid/RootNode.cs`, `Vent.cs`, `Heartwood.cs`,
   `BranchLattice.cs`, `Lane.cs`, `MapLoadException.cs`, `MapGridLoader.cs`,
   `MapGridLoaderTests.cs`) are clearly new; `Lane.cs`/`MapLoadException.cs` are
   permitted additions per story-plan AC 2/3 ("however the implementer splits them
   within `Grid/`"). Commands are exactly the AGENTS.md pair
   (`dotnet build BLOOMFALL.sln`, `dotnet test tests/Bloomfall.Sim.Tests`); the
   `--filter "FullyQualifiedName~MapGridLoaderTests"` variant matches AGENTS.md's
   "single test: add --filter". Baseline claim "11 passed" verified by inspection:
   ArchitectureTests 4 + SimTests 4 + RngTests 3 = 11 facts.

4. **Boundaries — PASS.** No Godot references: loader is pure `System.Text.Json`
   (BCL in net8.0, no package reference) in `Bloomfall.Sim` (csproj confirmed
   net8.0, zero Godot). Geometry lives in `data/maps/heartwood.json`, not C#; the
   only hardcoded 24×16 is the pre-existing `MapGrid` default contract.
   Wiring: story-plan's touchpoint says `Sim.cs` changes "only if wiring the loader
   into construction", and wiring is deferred to the M0 flow-field story; the plan
   keeps `Sim.cs`/`Run.cs` untouched and exercises the loader directly from tests,
   which keeps `SimTests` green. Consistent with the approved plan.

5. **Determinism — PASS.** Loader is pure parsing: no `Rng`, no `System.Random`
   (guard strings `new Random(`/`Random.Shared` avoided), no transcendentals —
   `Math.Abs` is explicitly allowed and is not in the guard's forbidden list
   (Sin/Cos/Tan/Asin/Acos/Atan/Exp/Log/Pow/Cbrt/Sinh/Cosh/Tanh/Hyperbolic only).
   No `RunState` changes; loader output stays plain records/structs.

6. **Size — PASS.** One coherent change: restructure one JSON file, add ~8 small
   types/loader in `Grid/`, extend `MapGrid` (chained ctor, overloads unambiguous:
   `new MapGrid()`/`(24,16)` → 1–2-arg ctor; 7-arg → rich ctor), add one test
   suite. Committable as one PR on `sdlc/M0-001-data-driven-map-load`.

## Golden JSON verification (explicitly requested)

All pinned geometry recomputed and confirmed:

- **Bounds (24×16, x∈[0,23], y∈[0,15]):** Heartwood [12,8], all 8 root nodes,
  both vents, all 15 lane tiles, all 24 lattice endpoints — every tile in bounds. ✓
- **Ring:** the 8 `root_nodes` are exactly the Moore-neighbors of [12,8]
  (all (x∈{11,12,13}, y∈{7,8,9}) except the center), pairwise distinct, none
  coincident with the Heartwood — matches GDD Appendix B "one ring of 8 Root Nodes
  around the trunk" and story-plan AC 1 verbatim. ✓
- **Vents:** vent_north [12,0] (north edge, column 12), vent_east [23,8] (east
  edge, row 8); ids pinned verbatim for M3 wave referential stability. ✓
- **Lanes:** lane_north [12,1]→[12,6] descends column 12 and ends orthogonally
  adjacent to ring node [12,7]; lane_east [22,8]→[14,8] runs west along row 8 and
  ends adjacent to ring node [13,8]; each vent is orthogonally adjacent to its
  lane's start tile. Matches story-plan AC 1 paths verbatim. ✓
- **Lattice:** all 12 segments are orthogonally adjacent pairs (Manhattan Δ=1),
  all endpoints in bounds, no duplicate unordered endpoint pairs (shared endpoints
  like [12,2] are distinct pairs — the plan's normalisation note handles this),
  and no endpoint lands on a feature tile. Chokepoints at y=2,4,6 (north) and
  x=16,19,22 (east) wall the lane tiles when grown — consistent with §3.2
  "candidate wall segments / maze-TD wall set". ✓
- **Distinctness:** Heartwood + 8 root nodes + 2 vents = 11 feature tiles, all
  pairwise distinct; no lane tile collides with a feature tile. ✓

## Additional grounding checks

- **Schema guard:** `DataFiles_ParseAndKeepExpectedShape` requires only top-level
  `id` + `grid` for `maps/*.json` (verified in ArchitectureTests.cs lines 112–116);
  the restructured golden file keeps both, and keeps `seasons: "fixed"` per the
  evaluation nit. Current skeleton (`root_nodes: 8`, `vents: ["vent_a","vent_b"]`,
  `heartwood` without tile) is fully replaced — no guard regression.
- **Default ctor contract:** `Sim.cs` line 24 does `grid ?? new MapGrid()`; the
  plan's chained `MapGrid(int width = 24, int height = 16)` preserves the
  parameterless/2-arg call with empty features and null Heartwood. `SimTests`
  (`new SimType(seed: 7)` etc.) and `Run.cs` (unchanged) stay green.
- **Validation order consistency:** traced each single-defect test through the
  pinned rule order — e.g. `grid.width = 0` fires `grid_dims` before any bounds
  rule; `root_nodes[0] = [24,0]` passes heartwood/count/side rules then fires
  `tile_bounds`; the appended duplicate lattice segment is index 12, matching the
  asserted `Field=="lattice[12]"`. Field strings (`grid.width`, `vents[1].side`,
  `lanes[0].path[5]`, `root_nodes[0]`, `vents[0].tile`) are consistent between the
  rule table and the tests.
- **Knowledge read-back:** both notes in `2026-12-backlog-001` are honoured —
  XML-comment-stripping caveat (source-scanning guards) and no-git-remote (local-only
  branch, PR deferred). The plan's phrasing "source-scanning guards strip XML
  comments" is slightly imprecise (stripping applies to the csproj Godot-reference
  guard only; the source-scanning guards read raw text), but the actionable advice
  — don't write `new Random(`/`Random.Shared`/transcendentals into new Sim source —
  is correct and the planned loader code trips nothing. Non-blocking nit.

## Required revisions

None.

## Notes for implementer (non-blocking)

- Temp files from `MutateGolden`/`WriteTemp` are never deleted; harmless for tests,
  consider cleanup in a later story if it matters.
- `Lane` is a `sealed record` with `IReadOnlyList<Vec2i> Path` — record equality
  compares the list reference, so golden-test lane assertions should compare paths
  element-wise (or via `Assert.Equal` on the tile sequences), not whole records.
- Keep the rule order in the table exactly as pinned; the plan's own fallback
  ("adjust the order, not the assertion") is the right escape hatch if a defect
  combo misfires.
