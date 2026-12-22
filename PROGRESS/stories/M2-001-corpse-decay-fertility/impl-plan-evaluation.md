---
story-key: M2-001-corpse-decay-fertility
step: 4
subject: impl-plan.md + story.md + story-plan.md + story-evaluation.md
subject-revision: f75cd7a + 77480cf4 + bebabe36 + 197e6e45 + d82811c7
evaluated-at: 2026-12-23T00:12:00Z
---

# Implementation Plan Evaluation: M2-001-corpse-decay-fertility

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 10 acceptance criteria from `story-plan.md` map to ≥1 test
   cycle via the criterion→test map: AC 1 → Cycle 3 (one-shot + list-order pins),
   AC 2 → Cycle 4 (conversion + occupied-tile idempotence), AC 3 → Cycle 5 (10 s trigger
   + step-off reset), AC 4 → Cycle 6 (proration at 0/15/44 s, cap at 45/90 s, rot-tile
   12/+0, empty-tile rejection, phase gate incl. Victory/Defeat per evaluator note 2,
   double-dip 20 Compost/8% per note 1), AC 5 → Cycle 2 (all 9 boundary values),
   AC 6 → Cycle 1 (golden load incl. `survives_season_turn_becomes_rot` per note 7 +
   three fail-fast rules), AC 7 → Cycle 7 (in/out of radius), AC 8 → Cycle 8 (formed-join
   Max pin + existing young-merge-0/continuation pins + both doc fixes), AC 9 → Cycle 9
   (twin-run JSON equality), AC 10 → Cycle 10 + per-cycle build/test gates.

2. **TDD ordering — PASS.** Every cycle states the failing test(s) before the minimal
   implementation and ends with red→green verify steps plus a full-suite check; cycles
   are ordered config → lookup → lifecycle → poison → harvest → Maw → doc fix →
   determinism → full gate, each leaving the suite green. Cycles 8/9 explicitly allow
   green-on-first-run contract pins — the accepted deviation pattern per knowledge M1-003
   item 6 (document in impl-report).

3. **Realism — PASS.** All referenced files verified in repo: `Sim.cs` (pinned step order
   defeat-gate → spawn → move → CombatStep → leak → defeat → trickle; `PlantOrganism`
   phase gate at Combat+Tending only; `RecordCorpseDeath` with `formed.Max(p => p.AgeSeconds)`
   / young-merge 0; Heartwood-null early return; pile aging `+= TickClock.Dt` in CombatStep (c)),
   `RunState.cs`, `GameCommand.cs` (`PlantRejection`/`PlantOutcome` shape), `CorpsePile.cs`
   (class doc + `AgeSeconds` doc both say "min" — the wrong docs AC 8 fixes), `Organism.cs`
   (no HP field, has `Tile`), `EconomyConfig.cs` (`ReadDouble`/`ReadInt` + `MapLoadException`
   contract), `FertilityMeter.cs` (value-only, no bands yet — evaluator note 5 correct),
   `CompostWallet.Grant`, `TickClock.Dt = 1/60`, `Vec2i.ChebyshevDistance` (used in Sim.cs),
   `Run.cs` load order map → enemies → waves → fertility → frames → organs (fertility load
   site confirmed). Test helpers verified: `MakeIsolatedCombatRun`/`KillAndSweep`/`MakeEnemy`/
   `AdvanceTicks` in `CorpsePileTests.cs`, `MakeTempDataRoot(fertilityOverrideJson)` in
   `EconomyTests.cs`, `ArchitectureTests.cs` (transcendental/no-Godot guards). New files
   (`RotTile.cs`, `CorpseDecaySystem.cs`, `CorpseDecayTests.cs`) are pre-listed in
   ARCHITECTURE §2 layout. `data/fertility.json` verified to carry every key the plan
   asserts (all 8 `corpse_pile` keys, 3 `maw` keys, 5 bands with exact values,
   M1-001 keys intact) — "no data edits" claim holds. Verify commands are exactly
   `dotnet build BLOOMFALL.sln` / `dotnet test tests/Bloomfall.Sim.Tests` (+ `--filter`).

4. **Boundaries — PASS.** Zero Godot references in all new/changed `Bloomfall.Sim` files;
   all gameplay numbers (45/90 s, 8/12 Compost, 0.04 gains/cap, 1.5× Maw rate, radius 1,
   band table) come from `data/fertility.json` via `EconomyConfig`, with Maw payout computed
   as `8 × 1.5` from data, not literals. The one code constant, `ToxicSoilSeconds = 10`,
   is a documented deviation (Risk #5: no data key exists; GDD C.1 line 482 is the source;
   a data key belongs to M5-001) — accepted, keep it pinned in the knowledge entry. New
   systems wired from `Run.cs` at the existing fertility load site; load order unchanged.

5. **Determinism — PASS.** No RNG drawn anywhere (decay/rot/poison/harvest/Maw are pure
   + − × ÷ and list-order table lookups; twin-run test pins it). `RunState` stays fully
   serializable: `RotTiles` is a plain `List<RotTile>` matching the `Organisms`/`CorpsePiles`
   list-scan convention; `CorpsePileState` is a serializable enum; bands live config-side,
   not on the meter or `RunState` (evaluator note 5). Float-drift risk handled correctly:
   seed `AgeSeconds = 44.9/89.9`, advance ~12 ticks, never assert exact tick counts for
   threshold crossings (Risk #1). Tick math verified: 45 s = 2700, 90 s = 5400, 10 s = 600
   ticks at `TickClock.Dt = 1/60`.

6. **Size — PASS.** One coherent economy change (pile lifecycle + harvest seam + band query
   + config extension + Maw stub + a doc fix), comparable to M1-003; single branch
   `sdlc/M2-001-corpse-decay-fertility`, one PR. Out-of-scope list is milestone-grounded
   (M2-002 tool belt/feeding, M2-003 Corruptor, M3-001 phase freeze, M3-002 waves,
   M5-001 mutation, M5-002 rot-feed stream, M6 Maw frames) and matches the step-2 approved
   scope.

## Notes for implementer

1. **Cycle 8 age arithmetic:** on the kill tick, CombatStep (c) ages existing piles before
   (d) records the merge, so the merged pile's age is `Max(formed ages)` already including
   that tick's aging — the test's "≈ max + Dt" tolerance absorbs it; pin with a precision
   tolerance, not exact equality.
2. **`Sim.CorpsePile` property name** (type `CorpsePileConfig`) does not collide with the
   `Entities.CorpsePile` type in C# (property vs type position), but keep the config type
   name distinct to avoid confusion in `Run.cs` wiring.
3. **Carry-forward per M1-001 knowledge item 3:** the ArchitectureTests fertility guard is
   presence-only (`fertility_bands` required) — the config extension stays additive-green;
   `starting_fertility: 0.2` untouched (item 6).
4. **Knowledge entry (post-merge)** must record: rot-feed named-stream doc drift (single
   unnamed `Rng` stream today, lands M5-002), >60% rot-bloom deferral, the C.1 ">60% zones"
   parenthetical vs ARCHITECTURE §3.4 no-fertility-condition discrepancy (evaluator note 3),
   and the `ToxicSoilSeconds = 10` code constant.
5. **Cycles 8/9 may go green immediately** (contract pins, shape already forced) — accepted
   per M1-003 knowledge item 6; document the deviation in impl-report.