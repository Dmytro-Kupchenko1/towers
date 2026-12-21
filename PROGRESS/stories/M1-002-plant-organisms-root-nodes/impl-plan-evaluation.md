---
story-key: M1-002-plant-organisms-root-nodes
step: 4
subject: impl-plan.md + story.md + story-plan.md + story-evaluation.md
subject-revision: 6ce0853 + 0097aecf + 07c27159 + 5a2c3512 + f7af0493
evaluated-at: 2026-12-21 14:22
---

# Implementation Plan Evaluation: M1-002-plant-organisms-root-nodes

## Verdict: APPROVED

Evaluated against the actual repo (all referenced files read): `Run.cs`, `Core/Sim.cs`,
`Core/RunState.cs`, `Core/RunPhase.cs`, `Entities/Organism.cs`, `Grid/MapGrid.cs`,
`Grid/MapLoadException.cs`, `Economy/SapWallet.cs`, `Economy/EconomyConfig.cs`,
`Core/Vec2i.cs`, `tests/Bloomfall.Sim.Tests/{EconomyTests,RunDataRootTests,ArchitectureTests}.cs`,
`data/{frames,organs,fertility}.json`, `data/maps/heartwood.json`, `BLOOMFALL_GDD.md`
Appendix A/B, and `PROGRESS/knowledge/2026-12-m1-001-sap-compost-wallets.md`.

## Checklist results

1. **Coverage — PASS.** Every AC 1–10 from `story-plan.md` maps to ≥1 named test in the
   plan's criterion→test table (verified row by row): AC1 → six catalog/data tests;
   AC2 → unknown-frame/organ rejection + `Run_MissingFramesJson_FailsFast`; AC3 →
   `PlantOrganism_AppliesImmediately_InOrder`; AC4 → Combat/Tending accepted, Scouting
   (default pinned) + Victory/Defeat rejected; AC5 → golden-node success, double-plant
   `Occupied`, non-node tiles (lane [12,5] and Heartwood [12,8] — both verified against
   `data/maps/heartwood.json`: 8 root nodes [11,7]…[13,9], Heartwood [12,8], [12,5] on
   lane_north), queryable occupancy; AC6 → 120→80 deduction, no-partial-spend (wallet 10
   unchanged), SapLevel untouched; AC7 → Bulb 2 organs ok / 3 rejected, Stalk 3 accepted
   (per-frame data), 0/duplicate organs per accepted Risk 6 defaults; AC8 → state pins +
   `RunState_Organisms_SerializeRoundTrip`; AC9 → `BulbThorn_Baseline_DataLevel`; AC10 →
   `SameSeed_SameCommandSequence_IdenticalState` + full regression on both test projects.

2. **TDD ordering — PASS.** All six cycles state failing tests first, then minimal
   implementation, then RED→GREEN→full-suite verification; ordering is dependency-correct
   (catalogs → organism shape/`RunState` → command seam + phase gate + Run wiring →
   occupancy → cost/sockets → pins) and the suite stays green between cycles because the
   Run wiring lands last in `Run.cs` (after fertility), preserving the RunDataRootTests
   per-file pins (verified: missing-map/enemies/waves all throw before the frames load).

3. **Realism — PASS.** Every referenced existing file exists and matches the plan's
   description: `MapGrid.RootNodes` (8 nodes in heartwood.json), `SapWallet.Spend` clamps
   at 0 and returns spent, `EconomyConfig` fail-fast + `{path}: [{rule_id}] {field} —
   {detail}` contract, `RunState.Phase` defaults to `Scouting` (RunState.cs line 13),
   `RunPhase` enum has all five phases, `Organism` is an unused stub (grep-verified: only
   its own definition), `Vec2i` is a `readonly record struct` (serializes cleanly),
   `Bloomfall.Game` references `Bloomfall.Sim` (csproj line 12 — GameCommand placement
   rationale holds). New files (`FrameCatalog.cs`, `OrganCatalog.cs`, `GameCommand.cs`,
   `PlantingTests.cs`) are clearly new. Commands are exactly `dotnet build BLOOMFALL.sln`
   / `dotnet test tests/Bloomfall.Sim.Tests` / `dotnet test tests/Bloomfall.Game.Tests`
   (both test projects exist). Pinned values cross-checked: Bulb 40 Sap + Thorn 12 DMG /
   1.0 RATE trace to GDD Appendix A line 304; sockets 2/3/2/3/4 to line 306 and
   `data/frames.json`; 8 Root Nodes to Appendix B line 409; starting_sap 120 to
   `data/fertility.json`. Unpinned frame costs (60/70/80/100) are explicitly marked
   tuning defaults for `data/frames.json` `$comment`.

4. **Boundaries — PASS.** All new code is in `Bloomfall.Sim` (net8.0, zero Godot —
   `ArchitectureTests.SimProject_HasZeroGodotReferences` keeps enforcing); numbers come
   from `data/` JSON (Cycle 5 pins "cost read from catalog — no hardcoded 40 in sim
   code"; Cycle 1 adds `sap_cost`/`dmg`/`rate` to the data files, top-level shapes
   unchanged so `DataFiles_ParseAndKeepExpectedShape` — verified its exact expectations —
   stays green); catalogs wired from `Run.cs` after the fertility block (order pinned,
   Risk 1); `GameCommand` lives sim-side per the step-2 evaluator note.

5. **Determinism — PASS.** Planting draws no RNG stream (no `Rng` use in the planned
   path; `SimSource_UsesNoUnseededSystemRandom` keeps enforcing); AC 10 test pins two
   same-seed runs → identical serialized `RunState`; `RunState.Organisms` is a
   `List<Organism>` with a `Vec2i Tile` (no `Dictionary<Vec2i,…>` keys — Risk 7/8), and
   Cycle 2's round-trip test guards the serializability contract (ARCHITECTURE §1/§5).

6. **Size — PASS.** One coherent, committable change: two additive data fields, two
   catalog loaders, one stub fleshed out, one `RunState` field, one command seam +
   `Sim.PlantOrganism`, Run wiring, one test suite, and a two-line `MakeTempDataRoot`
   helper touch — one PR on `sdlc/M1-002-plant-organisms-root-nodes` (depends-on M1-001
   `state: done` satisfied).

## Notes for implementer (non-blocking)

1. **Cycle 3 impact analysis overstates the EconomyTests breakage.** The five trickle
   tests, `SameSeed_IdenticalEconomyState`, `Run_StartingState_AppendixB`, and both
   `GrantWaveReward` tests all construct `Run` with `GoldenDataDir`, which carries
   frames.json/organs.json once Cycle 1 lands — they will not throw. The only test that
   strictly needs the `MakeTempDataRoot` copy is `Run_TrickleRate_ReadsFromData` (temp
   root + valid fertility override + Run construction reaches the frames load);
   `Run_MissingStartingKeys_FailFast` throws `MapLoadException starting_sap_missing` at
   the fertility step *before* frames load, and `Run_MissingFertilityJson_FailsFast`
   throws at fertility first. The prescribed helper patch (copy frames.json + organs.json)
   is still correct, necessary, and a sensible convention for all future temp roots —
   apply it exactly as specified; just don't be surprised that fewer tests than the plan
   claims actually depended on it.
2. **Knowledge alignment confirmed:** M1-001 entries #2 (set `RunPhase` directly until
   M3-001), #3 (additive keys fail fast), #4 (wallet Sap ≠ SapLevel), and #7 (pre-existing
   CS8600 at `Sim.cs:109` — verified that line is the `EnemyStats.TryGetValue` call;
   plan Risk 9 correctly scopes it out) are all correctly referenced. No other dated
   knowledge entries touch plant/organ work.
3. **GDD §6 line 79 "2–3 sockets" nit** (Spire = 4): plan Cycle 1 correctly keeps the
   per-frame table (2/3/2/3/4) and says not to "fix" the data to 2–3, matching the
   step-2 evaluator note.
4. **Scouting default pin:** `Plant_Scouting_Rejected` asserting
   `RunPhase.Scouting` as the fresh-run default is verified against `RunState.cs` line 13
   and M1-001 knowledge #2 — keep it.

## Required revisions

None.