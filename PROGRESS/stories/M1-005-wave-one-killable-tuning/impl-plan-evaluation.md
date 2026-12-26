---
story-key: M1-005-wave-one-killable-tuning
step: 4
subject: PROGRESS/stories/M1-005-wave-one-killable-tuning/impl-plan.md
subject-revision: 2ca6b43 + 267ebf45
evaluated-at: 2026-12-26 20:45
---

# Implementation Plan Evaluation: M1-005-wave-one-killable-tuning

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 7 ACs map to ≥1 test/record: AC 1 → `WaveOne_ThreeBulb_FrontRow_CleanClear_Pinned` (cycle 1); AC 2 → `WaveOne_OneBulb_FrontRow_LeakFloor_Pinned` (cycle 1); AC 3 → worklog before/after table (cycle 3 item 4); AC 4 → `FirstEngagement_AtLeast3TilesBeforeHeartwood_Pinned` (cycle 2); AC 5 → wave-2 leak pin + wave-2 economics pin + wave-4 smoke (cycle 2); AC 6 → `WaveOne_ClearDuration_FeelBand` + worklog record (cycles 1/3); AC 7 → build + both suites + scripted-loop (cycle 3). The criterion→test table in the plan matches the story-plan ACs one-for-one.

2. **TDD ordering — PASS (with note).** Cycle 1 is strict RED→GREEN: the new `WaveOneKillabilityTests.cs` is written first and the plan documents the expected RED values against today's data (3-bulb 5 kills/1 leak/98/clear 309; test 3 fails 309 < 1200), with the data retune as the GREEN slice. Cycles 2–3 add pin-hardening/regression tests that are green on first run against the already-retuned data; the plan explicitly documents this and supplies the RED evidence (wave-2 pin fails at 5 leaks pre-retune; AC 1/6 RED probe values). For a data-only retune story this is a sound adaptation — the behavioral change all lands behind cycle 1's RED. Suite stays green between cycles via each cycle's verify gate.

3. **Realism — PASS.** Every referenced file exists and contains the pins the plan claims to re-pin (verified by targeted read):
   - `data/enemies.json`: cinderling 3.0 t/s / 20 HP / leak 2 ✓; `data/waves/heartwood.json`: wave 1 interval 30, wave 2 N interval 30 + E pair start_due 180 ✓; `data/maps/heartwood.json`: vent_north (12,0), lane_north (12,1)–(12,6), Heartwood (12,8), root nodes incl. (11,7)/(12,7)/(13,7) ✓.
   - `WaveOneLoopTests.cs`: spawn pins {1,30,…,150,290,319}, completion 289, window 340, march spawn+159 ✓.
   - `WaveScriptTests.cs`: north spawn+159 / east spawn+219 march pins, completion timeline 289/717/1307/2047 ✓ (the 12-wave cascade is correctly flagged as the biggest re-pin surface, cycle 1).
   - `CombatTests.cs`: `BulbThorn_KillsCinderlingWithin150Ticks` exists with the 60/81/130 golden arithmetic ✓; `WaveDataTests.cs` line 81 wave-1 interval 30 pin ✓; `EnemyStatsDataTests.cs` cinderling 3.0f pin ✓; `PhaseStateMachineTests.cs` ~349 and `EnemyMarchTests.cs` ~137 last-leak pins ✓; `QaScriptTests.cs` tick-258 arm pin + no-plant 12-Sap timeline ✓.
   - `Boot.cs` `ScriptTickBudget = 4000` confirmed (line 63); plan's budget-fit check in cycle 3 is the right gate.
   - Test commands are exactly `dotnet build BLOOMFALL.sln` / `dotnet test tests/Bloomfall.Sim.Tests` (+ `tests/Bloomfall.Game.Tests` for AC 7).

4. **Boundaries — PASS.** Retune is data-only (2 JSON files); no sim seam needed and none recorded — probe confirmed CombatStep/PlantOrganism/wave loader untouched. No Godot references introduced in `Bloomfall.Sim`; all numbers stay in `data/` with the retune rationale in `$comment` fields. No new systems, so no `Run.cs` wiring. The only possible C# touch is the conditional `ScriptTickBudget` bump in `src/Bloomfall.Game` (view-side, recorded in worklog) — acceptable and gated.

5. **Determinism — PASS.** Seed 1234 everywhere; no RNG in the combat/feasibility path (step-2 evaluation verified Targeting Id tie-break + RNG-free CombatStep); bot inputs are `GameCommandPlantOrganism` commands only; `RunState` stays serializable. The wave-2 3-leak pin sitting exactly on the ≤ 3 budget boundary is deterministic (no RNG) and is flagged as Risk 2 with the right mitigation (test comment).

6. **Size — PASS.** One coherent PR: 2 data files + 1 new test file + ~10 existing test files re-pinned + worklog record. The WaveScriptTests 12-wave cascade is large but bounded and explicitly budgeted in cycle 1 (Risk 1).

## Arithmetic sanity-check (dispatch ask — verified, not trusted)

- **March math:** 5.0 t/s = 12 ticks/tile. North 8 tiles (vent (12,0) → Heartwood (12,8)) = 96 ticks → leak at spawn+95 ✓ (matches the existing spawn+159 convention at 20 ticks/tile: 8×20 = 160). East 11 tiles: 3.0 → spawn+219 ✓, 5.0 → 132 ticks → spawn+131 ✓ (matches plan's WaveScriptTests re-pin).
- **Wave-1 clear 1284 ticks:** last spawn due 1200 (interval 240, 6 spawns spanning 1–1200) + ~84-tick kill latency = 1284 ✓; 1284 ∈ [1200, 2400] ✓; 1284/60 = 21.4 s ✓. Interval 240 ≥ volley cadence (~55) → each cinderling faces a fresh volley → 3-bulb clean clear is structurally sound.
- **1-bulb:** leaks at spawn+96 for spawns {240, 480, 720, 960} = {336, 576, 816, 1056} ✓ = 4 leaks ≥ 3; kills t86 (spawn 1) and t1285 (spawn 1200) consistent with the ~48-tick banded thorn period and 2-hit kill; SapLevel 100 − 4×2 = 92 ≤ 94 ✓.
- **Wave 2 (N interval 60):** N spawns {1285…1704}, one N leak at t1620 = spawn 1524 + 96 ✓; E pair {1464, 1494} + 132 = {1596, 1626} ✓ → exactly 3 leaks = budget ✓; SapLevel 100 − 6 = 94 > 0 ✓. (First spawn delta is 59 not 60 — activation off-by-one; plan says pin empirically, fine.)
- **Economics:** wave 1: 120 − 3×40 + 30 reward + 2 trickle (21.4 s ÷ 8 s) = 32 ✓; wave-2 trickle +1 → 33 < 40 → 4th bulb unaffordable ✓ (evaluator note 4 resolved).
- **Fertility band:** 0.2 → ×1.25 → 15 DMG / 48-tick period / 2-hit kill (30 ≥ 20 > 15) ✓; corruptor 50 HP → 4 hits (3×15 = 45 < 50) ✓.
- **GDD Appendix B:** no pinned lever moved — wave-1 shape (6 Cinderlings/North), Cinderling 20 HP/leak 2, thorn 12/1.0, Bulb 40, starting Sap 120 all untouched; speed and interval are M0-002 invented tuning ("balance passes may retune" per the data comments). No CONSISTENCY_AUDIT row required — correct per story-plan AC 3; the plan records the wave deltas for downstream M3a-009 in the worklog ✓.

## Notes for step 5 (non-blocking)

1. **Rationale-text drift:** the lever table's latency approximations ("solo kill contact+72 ≈ spawn+108", "3-bulb volley contact+24 ≈ spawn+60") disagree slightly with the plan's own probe numbers (solo kills at spawn+85: t86/t1285; 3-bulb kills at spawn+53/71/84/84). The probe numbers are self-consistent and govern (all pins are "pin empirically"), but the worklog before/after record should state the measured latencies, not the table's approximations.
2. **PhaseStateMachineTests ~line 349 misattribution:** that test is a truncated single-spawn script (spawn 1 + 159 → asserts 160; re-pin is 1 + 95 = 96), while the "last spawn (tick 150) + 159" phrasing and the plan's 1295 value belong to `EnemyMarchTests.cs` line 137 (last spawn 1200 + 95 = 1295 ✓). Both files are flagged for empirical re-pin, so the conflation is harmless — just don't copy 1295 into the PhaseStateMachine pin.
3. **WaveScriptTests non-cinderling marches:** husk 1.5 t/s east = 11 tiles × 40 = spawn+439 (unchanged); only cinderling march pins shift — the plan already scopes this correctly.
4. **QaScriptTests tick-258 golden:** at interval 240, tick 258 carries spawn 1 (~17 ticks marched) and spawn 2 (~17 ticks) near (12,1) — the "2 enemies at 12,6/12,5" golden shifts; re-derive empirically per the plan.

VERDICT: APPROVED — PROGRESS/stories/M1-005-wave-one-killable-tuning/impl-plan-evaluation.md