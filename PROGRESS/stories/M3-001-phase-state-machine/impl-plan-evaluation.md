---
story-key: M3-001-phase-state-machine
step: 4
subject: story.md + story-plan.md + story-evaluation.md + impl-plan.md
subject-revision: f120bf1 + 1f037895 + 4517d636 + c329ca94 + 22e49e3d
evaluated-at: 2026-12-22 17:33
---

# Implementation Plan Evaluation: M3-001-phase-state-machine

## Verdict: APPROVED

Grounded against the repo (not just the plan text): `src/Bloomfall.Sim/Core/Sim.cs`
(step 5b auto-advance + `Script.HasWave(wave + 1)` terminal, strict-Combat sap trickle
step 7, tool cooldowns step 8, `ResetOverfeedCounter()` seam at line 501 that nothing
calls), `Core/GameCommand.cs` (record-struct + rejection-enum pattern), `Core/RunState.cs`
(`Phase` defaults `Scouting`; `CompostFedThisPhase`/`OverfeedTriggered`/`LastRewardedWave`/
`WaveActiveSinceTick` all exist and serialize), `Run.cs` (sets no `Phase`; sap-only waves
5–11 excluded from the script at lines 98–99; `WaveSapRewards` parsed at line 169;
`vents_by_wave` unparsed), `Waves/WaveScript.cs`, `src/Bloomfall.Game/Scenes/Boot.cs`
(hard-kick `State.Phase = Combat; State.Wave = 1` at line 72), `data/waves/heartwood.json`
(waves 1–11; rewards 30/35/40/45 then 54/60/66/72/78/84/90; wave 1 = 6 × cinderling /
vent_north / +30; wave 4 = 8 × cinderling + 3 × corruptor / vent_east / pressure / +45;
`vents_by_wave` covers waves 1–4 only), `data/fertility.json`
(`overfeed_trigger_compost_per_tending_phase: 40`), ARCHITECTURE §3.1 (phase loop,
zero-tick-frozen Tending incl. tool cooldowns, action matrix) and §3.14 (determinism),
test pins 309/738/1328/2068 (`WaveScriptTests` lines 106–110, 169), and both knowledge
notes (m2-002: phase-reset wiring assigned to M3-001; m1-004: Boot kickoff pattern).

## Checklist results

1. **Coverage — PASS.** All 11 story-plan ACs map to named tests (the plan renumbers:
   its AC 3 = story AC 5 sap-only, AC 5 = story AC 2/3 Victory table-driven, ACs 7–8 =
   story AC 8 split). Story AC 7 (cooldown freeze through a real transition) is the only
   AC without its own pin — it folds into the Cycle-1 `ScoutingFrozen_TendingFrozen_VictoryFrozen`
   freeze test; add the assertion (Notes 2). AC 11's manual half is pinned to the step-6b
   scripted walk + headless `Bloomfall sim tick` log.
2. **TDD ordering — PASS.** Cycle 0 records a green baseline; Cycle 1 writes named failing
   tests, Cycle 2 makes them green + does the mechanical rework the freeze forces (suite
   green after every cycle); Cycles 3–8 are explicit RED→GREEN pairs; Cycle 9 is final
   verification + headless smoke. Cycle 1's forward-reference to `Ready()` is handled
   honestly (write the test against the seam, add the one-line transition in the same cycle).
3. **Realism — PASS.** Every referenced existing test file exists (WaveScriptTests,
   DeterminismTests, WaveOneLoopTests, EnemyMarchTests, RotBloomTests, CorpsePileTests,
   CorruptorPoisonTests, ToolBeltTests, HarvestSourceTests, HudLabelTests, ClickToPlantTests,
   ViewSyncEntityTests); `PhaseStateMachineTests.cs` and `GameCommandReady.cs` are correctly
   new. Verification commands match AGENTS.md exactly (`dotnet build BLOOMFALL.sln`,
   `dotnet test tests/Bloomfall.Sim.Tests`, `dotnet test tests/Bloomfall.Game.Tests`,
   `dotnet run --project tools/SyncData`, the headless Godot command). Pins verified
   (309/738 completions, reward table, threshold 40, Boot line-72 hard-kick, Run.cs sets no
   Phase, `vents_by_wave` unparsed, `Script.HasWave`/`TryGetActive` exist).
4. **Boundaries — PASS.** All sim changes live in `src/Bloomfall.Sim` (zero Godot refs;
   `RunState` gains no fields — stays serializable for M3-003); Boot/Hud changes in
   `src/Bloomfall.Game`. Numbers trace to `data/` (heartwood.json rewards, fertility.json
   overfeed 40); heartwood.json stays read-only except the `vents_by_wave` parse.
   `GameCommandReady` mirrors the existing command + outcome-enum pattern.
5. **Determinism — PASS.** No new RNG streams; transitions are pure state changes over
   existing serializable fields (§3.14, AGENTS.md). Cycle 8 pins same-seed identical state
   (Tick/Phase/Wave/LastRewardedWave/WaveActiveSinceTick/wallets/entities) across a full
   transition sequence; the `WaveActiveSinceTick` relative-dues convention is preserved and
   re-anchored on `Ready()`.
6. **Size — PASS.** One story, one branch (`sdlc/M3-001-phase-state-machine`), 10 cycles,
   scope matches the story-plan in/out lists (M3-002/003/005, M4-002, M5 explicitly
   deferred) — a single PR.

## Notes (non-blocking, for the implementer)

1. **Cycle 5 wave-4 terminal ambiguity — resolve as table-terminal.** Cycle 2/5 pin
   `Script.HasWave(wave + 1) == false → Victory`, but the script only contains waves 1–4
   (Run.cs lines 98–99 skip sap-only waves), so that check fires at wave 4 — while the
   Cycle-5 full-chain test requires wave 4 to *park* in Tending and Ready to reach wave 5.
   Recommended resolution (matches story-plan AC 3, "If the table has no next wave, Ready
   sets `Phase = Victory`", and AC 5's sap-only reachability): the terminal check is against
   the **wave table** (heartwood.json, waves 1–11) — wave-4 completion parks Tending,
   `Ready()` arms the next table wave, and Victory fires when the table has no next wave
   (Ready from wave-11 Tending → Victory). Pin
   `PhaseStateMachine_Wave4CompletionVictoryIsTableDriven` against a truncated table
   (inline definitions/reward table ending at wave 4) so "wave-4 completion → Victory, no
   wave 5" holds there; against the real 11-wave table wave 4 parks. The alternative
   (script-terminal, Victory at wave 4) also works but makes the full chain rely on Cycle
   1's forced-state fallback (`LastRewardedWave = 4`, force wave 5). Either way, no
   hardcoded `wave == 11`; the check extends for free when M3-002 adds compositions.
2. **Story AC 7 cooldown freeze needs an explicit pin.** Add to
   `PhaseStateMachine_ScoutingFrozen_TendingFrozen_VictoryFrozen`: spend a tool cooldown in
   Combat, park Tending, advance → cooldown unchanged (frozen per ARCHITECTURE §3.1);
   resume Combat → countdown resumes from the frozen value. The behavior is already shipped
   (Sim.cs step 8) and the Combat-only freeze subsumes it; the pin is one assertion.
3. **BeginWave off-phase rejection.** Story-plan AC 1 (and its test strategy) pins
   BeginWave-called-from-other-phases → rejected, no state change; the Cycle-4
   `CommandMatrix_AcrossPhases` sweep lists only the six commands — add BeginWave's
   off-phase rejection there.
4. **Cycle 3's `FreshRunStartsScouting` is a pin, not a true red** — verified
   `RunState.Phase` already defaults to `Scouting` and `Run.cs` never sets it. The real
   behavior change is the Boot rework (replace the line-72 hard-kick with `BeginWave()`).
   Fine as written; just don't expect that test to fail first.
5. **File-location nit.** Story-plan's touchpoint puts `GameCommandReady` in
   `Core/GameCommand.cs`; the plan creates `Core/GameCommandReady.cs`. Pattern preserved —
   acceptable either way.