---
story-key: M1-002-plant-organisms-root-nodes
step: 2
subject: PROGRESS/stories/M1-002-plant-organisms-root-nodes/story.md + PROGRESS/stories/M1-002-plant-organisms-root-nodes/story-plan.md
subject-revision: 6ce0853 + 8ee0d61d + 5a2c3512
evaluated-at: 2026-12-21 14:00
---

# Story Evaluation: M1-002-plant-organisms-root-nodes

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** `story.md` carries story, context, draft ACs, and constraints;
   `story-plan.md` adds restatement, 10 refined ACs, explicit in/out scope, touchpoints,
   dependencies, 9 risks/open questions, and a concrete test strategy. Nothing missing.

2. **Testability — PASS.** Every AC (1–10) maps to a named test in the suggested
   `PlantingTests.cs` suite (data integrity, phase gate, occupancy, cost, sockets, organism
   state + JSON round-trip, baseline, determinism) plus regression on existing suites; all
   run under `dotnet test tests/Bloomfall.Sim.Tests` with `dotnet build BLOOMFALL.sln` as the
   build gate. No untestable ACs.

3. **GDD alignment — PASS.** Verified against sources:
   - Bulb+Thorn baseline **12 DMG / 1.0 RATE / 40 Sap** traces to GDD Appendix A (line 304:
     "a bare Bulb frame with one Thorn organ ≈ 12 DMG at 1.0 RATE ≈ 12 DPS for 40 Sap").
   - Sockets **Bulb 2, Stalk 3, Maw 2, Bloom 3, Spire 4** match `data/frames.json` and GDD
     Appendix A line 306 exactly.
   - Starting state **120 Sap / 0 Compost** matches Appendix B + the CONSISTENCY_AUDIT
     verified-consistent ledger, and `data/fertility.json` already carries `starting_sap: 120`
     (M1-001). Heartwood = one ring of **8 Root Nodes** (Appendix B line 409, ARCHITECTURE §3.2).
   - Plant phase legality (Scouting ✗ / Combat ✓ / Tending ✓) matches the ARCHITECTURE §3.1
     action matrix.
   - No CONSISTENCY_AUDIT contradictions touch this story (Maw lane placement and Spire
     Compost cost are deferred consistently in the plan's Out scope).

4. **Architecture alignment — PASS.** Everything lives in `Bloomfall.Sim` (net8.0, no Godot —
   `ArchitectureTests.SimProject_HasZeroGodotReferences` enforces); numbers go in `data/`
   (additive `sap_cost`/`dmg`/`rate` fields, top-level shapes unchanged so
   `DataFiles_ParseAndKeepExpectedShape` stays green — verified its exact expectations);
   fail-fast load follows the M1-001 `Run.cs`/`MapLoadException` pattern; `RunState.Organisms`
   stays JSON-serializable (mercy checkpoint/replay, ARCHITECTURE §1/§5). M1 scope matches
   ARCHITECTURE §8 ("Root Node placement, Bulb+Thorn").

5. **Scope — PASS.** One task: two additive data fields, two catalog loaders, flesh out the
   existing `Organism` stub (frame id/slots/stage fields already exist), add `RunState.Organisms`,
   one `GameCommand.PlantOrganism` seam with four validations, one test suite. Combat, view
   wiring, growth, phase transitions, grafting, and Maw lane placement are explicitly out and
   assigned to named later stories. No hidden mega-feature.

6. **Determinism — PASS.** Planting is pure validation/arithmetic and draws no RNG stream
   (ARCHITECTURE §3.14); AC 10 tests same seed + same command sequence → identical state, and
   no unseeded `System.Random` is introduced (`SimSource_UsesNoUnseededSystemRandom` keeps
   enforcing).

## Required revisions

None.

## Notes for implementer

- **GameCommand placement:** ARCHITECTURE §2 lists `Input/GameCommand.cs` under
  `Bloomfall.Game`, but the plan puts the type sim-side in `Bloomfall.Sim/Core/`. This is the
  right call — §3.1 has commands apply to run state in the sim, §9 forbids direct UI mutation
  except through commands, and `Bloomfall.Game` references `Bloomfall.Sim`, so M1-004's
  `InputMapper` can emit the same type. Keep the type in the Sim project; don't duplicate it.
- **`Organism` current shape:** the stub uses public *fields* (`FrameId`, `OrganSlots`, …) and
  System.Text.Json serializes public fields by default, so round-trip works either way; the
  plan's `{ get; set; }` guidance (Risk 7) is fine and matches `SapWallet`. Add node tile +
  keep the list-of-organisms shape (no `Dictionary<Vec2i, …>` keys).
- **Occupancy source of truth:** `MapGrid.RootNodes` already exists (verified; 8 nodes in
  heartwood.json per `MapGridLoaderTests`). Validate plant tiles against it; list-scan at 8
  nodes is fine (Risk 8).
- **Phase default:** fresh `Run` is `Scouting` where planting is illegal — set `RunPhase`
  directly in the planting suite (M1-001 knowledge #2) and pin it explicitly so M1-004 doesn't
  rediscover it (plan Risk 4).
- **GDD §6 body wording nit (not a blocker):** §6 line 79 says organs slot into "2–3 sockets"
  while the frame table/Appendix A give Spire 4. The plan correctly uses the per-frame table
  (2/3/2/3/4); no change needed, but don't "fix" the data to 2–3.
- **Risk 6 defaults accepted:** 0..sockets organs allowed, duplicate organ ids allowed — GDD is
  silent and the defaults are reasonable for M1; revisit only if a later story needs a ≥1 rule.
- **Regression set:** `EconomyTests`, `ArchitectureTests`, `SimTests`, `RunDataRootTests` must
  stay green unchanged; `RunDataRootTests` pins per-file exception behavior — keep the new
  frames/organs loaders' exception contract consistent with it.
