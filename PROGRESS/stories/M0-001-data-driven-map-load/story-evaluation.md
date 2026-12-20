# Story Evaluation: M0-001-data-driven-map-load

## Verdict: APPROVED

Evaluated: `story.md` + `story-plan.md` (step 1, incorporating all five prior revisions)
against BLOOMFALL_GDD.md v1.3, ARCHITECTURE.md, CONSISTENCY_AUDIT.md,
`data/maps/heartwood.json`, `src/Bloomfall.Sim/Grid/MapGrid.cs`, `src/Bloomfall.Sim/Core/Sim.cs`,
`tests/Bloomfall.Sim.Tests/ArchitectureTests.cs`, and knowledge `2026-12-backlog-001`.

## Checklist results

1. **Completeness — PASS.** Story, restatement, refined acceptance criteria (6, numbered),
   scope IN/OUT, touchpoints, dependencies/constraints, risks & open questions, and test
   strategy are all present. Prior-gap item (missing `story-plan.md`) is resolved.

2. **Testability — PASS.** Every AC maps to an automated test: AC 4 golden-file test pins
   all geometry from AC 1; AC 5 has a malformed-input test per validation rule (AC 3),
   asserting file path + offending field + rule id; AC 6 relies on existing ArchitectureTests
   guards plus `dotnet test tests/Bloomfall.Sim.Tests`. Plan explicitly states no manual
   checks required.

3. **GDD alignment — PASS.** All pinned values trace to the GDD:
   - Ring of 8 Root Nodes around the trunk — Appendix B (Map spec).
   - Two open lanes converging on the Heartwood — Appendix B.
   - Two Vents, North + East — Appendix B; wave table's N/E/N+E usage is consistent with
     pinning `vent_north`/`vent_east` ids.
   - `seasons: "fixed"` — Appendix B Eternal Summer (tutorial exception to §4).
   - `sap_level: 100` — Appendix B starting state; verified-consistent in
     CONSISTENCY_AUDIT ledger ("Starting state: … Heartwood 100 Sap Level … Appendix B ↔ §7").
   - Grid 24×16 is honestly attributed to ARCHITECTURE §3.2 ("small"), the current
     `MapGrid` default, and the skeleton JSON — the GDD indeed states no dimensions.
   No new GDD numbers introduced; no CONSISTENCY_AUDIT contradiction relevant.

4. **Architecture alignment — PASS.**
   - `src/Bloomfall.Sim/Grid/` with `MapGridLoader.cs`, `RootNode.cs`, `Vent.cs`,
     `Heartwood.cs`, `BranchLattice.cs` matches the ARCHITECTURE §2 layout exactly.
   - Geometry lives in `data/maps/heartwood.json` (§2 canonical data; §9 data drift).
   - §3.2 map-model semantics respected: Root Nodes = fixed build platforms, lattice =
     candidate wall segments, vents = spawn points, Heartwood = Sap Level owner +
     flow-field goal; "design for z, implement flat" honored.
   - `Blocked` mutability contract preserved; no grow/prune or Maw logic added.
   - `RunState` serializability (§5) noted; loader output stays plain data.
   - M0 positioning correct per §8 (M0 exit: Cinderlings walk North vent → Heartwood).
   - net8.0 / zero Godot enforced by existing guards; `Sim.cs`'s `grid ?? new MapGrid()`
     default-constructor risk is correctly identified (verified against source).

5. **Scope — PASS.** One implementable task: restructure one JSON file, add one loader +
   small types, extend `MapGrid`, add one test suite. OUT list cleanly defers grow/prune
   (M1/M3), Maw logic, z-axis, other maps, vent-per-wave scheduling (M3), flow field, and
   RunState changes. No hidden mega-features.

6. **Determinism — PASS.** Map loading is pure data parsing; no `Rng` streams, no
   `System.Random`. Plan explicitly notes the `SimSource_UsesNoUnseededSystemRandom`
   guard and the knowledge note about XML-comment stripping in source-scanning guards.

## Golden-coordinate topology check (explicitly requested)

All pinned coordinates verified in-bounds for 24×16 (x∈[0,23], y∈[0,15]) and
topologically consistent with GDD Appendix B:

- **Heartwood [12,8]** — in bounds; trunk center. ✓
- **8-neighbor ring** ([11,7],[12,7],[13,7],[11,8],[13,8],[11,9],[12,9],[13,9]) — exactly
  the 8 Moore-neighbors of [12,8]; all in bounds, pairwise distinct, none coincident with
  the Heartwood. Matches "one ring of 8 Root Nodes around the trunk". ✓
- **vent_north [12,0]** (north edge, column 12) and **vent_east [23,8]** (east edge,
  row 8) — in bounds; matches "Two Vents (North and East)". ✓
- **lane_north** [12,1]→[12,6] (column 12) ends adjacent to ring node [12,7];
  **lane_east** [22,8]→[14,8] (row 8) ends adjacent to ring node [13,8]. Both converge on
  the Heartwood ring, overlap no feature tiles. Matches "two open ground lanes converging
  on the Heartwood". ✓
- **12 lattice segments** (6 per lane at y=2,4,6 and x=16,19,22): every endpoint pair is
  orthogonally adjacent (Δ of exactly 1 on one axis), all endpoints in bounds, no
  duplicates, no endpoint coincides with a feature tile. Grown segments wall the lane
  tiles ([12,y] for north, [x,8] for east) — consistent with §3.2 "candidate wall
  segments / maze-TD wall set" chokepoint semantics. ✓

## Required revisions

None.

## Notes for implementer

- **Minor doc-accuracy nit (non-blocking):** the plan's schema-restructuring risk says
  losing `seasons: "fixed"` would fail `ArchitectureTests`. In fact
  `DataFiles_ParseAndKeepExpectedShape` only enforces top-level `id` and `grid` for
  `maps/*.json` (verified in `ArchitectureTests.cs`). Keep `seasons` anyway — it is
  semantically correct (Appendix B Eternal Summer) — but the mechanical guard is just
  `id`/`grid`.
- The plan's XML-comment-stripping note refers to the csproj Godot-reference guard
  (knowledge 2026-12-backlog-001); the advice "don't regress either guard" stands.
- `Sim.cs` currently does `Grid = grid ?? new MapGrid()` with a parameterless 24×16
  default. Keep that constructor working (empty features) or update call sites
  deliberately — the plan already flags this; don't silently break M0 flow-field work.
- Vent ids `vent_north`/`vent_east` are pinned for M3's `data/waves/heartwood.json`
  referential stability — keep them exactly as spelled.
- Verification: `dotnet build BLOOMFALL.sln` + `dotnet test tests/Bloomfall.Sim.Tests`
  must stay green, including existing `ArchitectureTests`, `SimTests`, `RngTests`.
- Step 6 PR flow: no git remote is configured (knowledge 2026-12-backlog-001) — local-only
  until a remote is added; not a blocker for this story.