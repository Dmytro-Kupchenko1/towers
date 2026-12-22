---
story-key: M3-001-phase-state-machine
step: 3
subject: story.md + story-plan.md + story-evaluation.md
subject-revision: f120bf1 + 1f037895 + 4517d636 + c329ca94
produced-at: 2026-12-22 17:23
---

# Implementation Plan: M3-001 — Phase state machine (Scouting → Combat → Tending)

Approach: strict TDD. New behavior gets a named failing test first (`PhaseStateMachineTests.cs`
for the machine itself; targeted tests for the command seam and preview), then the minimal
implementation to make it green. Mechanical reworks (existing tests that drive ticks in
non-Combat phases) happen in Cycle 2 alongside the freeze, because the freeze is what breaks
them — the suite must be green after every cycle.

## Criterion → test map

| AC | Automated test (file) | Manual |
|----|----------------------|--------|
| 1 (Scouting→Combat→Tending, Ready resumes Combat, frozen Tending) | `PhaseStateMachineTests.cs`: `PhaseStateMachine_ScoutingBeginWaveEntersCombat_TendingReadyEntersCombat` | AC 11 via AC 6b's GUI walk |
| 2 (wave N completion → park Tending, wave N+1 arms on Ready) | `PhaseStateMachineTests.cs`: `PhaseStateMachine_Wave1CompletionParksTending_ReadyArmsWave2`, `PhaseStateMachine_Wave2CompletionParksTending` | — |
| 3 (sap-only waves 5–11 complete via sap gate) | `PhaseStateMachineTests.cs`: `PhaseStateMachine_SapOnlyWave5CompletesOnSapGate_LockedUntilTendingReady` | — |
| 4 (non-Combat frozen) | `PhaseStateMachineTests.cs`: `PhaseStateMachine_ScoutingFrozen_TendingFrozen_VictoryFrozen` | — |
| 5 (wave-4 Victory stays table-driven) | `PhaseStateMachineTests.cs`: `PhaseStateMachine_Wave4CompletionVictoryIsTableDriven` | — |
| 6 (command matrix + Ready gate) | `PhaseStateMachineTests.cs`: `PhaseStateMachine_CommandMatrix_AcrossPhases`; `GameCommandReadySeam.cs` tests: `ReadySeam_ScoutingRejected_TendingAccepted_CombatRejected` | — |
| 7 (over-feed reset at Tending entry) | `PhaseStateMachineTests.cs`: `PhaseStateMachine_OverfeedCounterResetsAtTendingEntry` | — |
| 8 (Combat feed never feeds the Tending latch) | `PhaseStateMachineTests.cs`: `PhaseStateMachine_CombatFeedingNeverCountsTowardTendingLatch` | — |
| 9 (Ready preview) | `PhaseStateMachineTests.cs`: `PhaseStateMachine_ReadyPreview_Wave1AndWave4` | — |
| 10 (determinism) | `DeterminismTests.cs`: `Determinism_TwoRunsWithTransitions_IdenticalState` (+ reworked existing tests) | — |
| 11 (boot + HUD) | `HudLabelTests.cs`: `HudLabels_Format_IncludesPhase`, `Hud_PhaseLabelUpdatesOnTransition` | Step 6b scripted boot walk + headless log (`Bloomfall sim tick`) |

## TDD cycles (ordered)

### Cycle 0 — Branch + baseline red

1. `git checkout -b sdlc/M3-001-phase-state-machine` (from current main).
2. Baseline: `dotnet build BLOOMFALL.sln && dotnet test tests/Bloomfall.Sim.Tests && dotnet test tests/Bloomfall.Game.Tests` — all green before any change. Record the counts.

### Cycle 1 — RED: state machine + freeze + park-in-Tending (ACs 1–5, 7)

Write `tests/Bloomfall.Sim.Tests/PhaseStateMachineTests.cs`. Shared harness (private in the file):

```csharp
private static Bloomfall.Sim.Run MakeRun()
{
    var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir); // repo-root walk, M1-004/M2-002 pattern
    run.Sim.State.Phase = RunPhase.Combat;      // existing helpers already do this
    run.Sim.State.Wave = 1;
    run.Sim.SapTricklePerSecond = 0;            // isolate completions from trickle
    return run;
}
```

Failing tests:

- `PhaseStateMachine_ScoutingBeginWaveEntersCombat_TendingFrozen`: fresh `Run` is Scouting (assert default phase is Scouting — the Run constructor must stop setting Combat, see Cycle 3; until then construct via the seam where available). `run.Sim.BeginWave()` → Combat. Advance to wave-1 completion (empirical: last cinderling leaks at tick 309 per M2-003 pin) → phase Tending, `Tick` frozen (call `Advance` N times, assert `Tick` unchanged, no spawns, no movement, wallets unchanged). `run.Sim.Ready()` (Cycle 2 stub-land; in Cycle 1 call the transition directly if the seam doesn't exist yet — write the test against `Ready()` and add the one-line seam `public void Ready() { State.Phase = RunPhase.Combat; State.Wave++; State.WaveActiveSinceTick = Tick; }` in the same cycle) → Combat, wave 2 armed, spawns resume.
- `PhaseStateMachine_Wave1CompletionParksTending_ReadyArmsWave2`: leak-only wave 1 to tick 309 (exact existing pin): assert `Wave == 1`, `Phase == Tending` at 309; tick frozen; `Ready()` → `Wave == 2`, `Phase == Combat`, `WaveActiveSinceTick == Tick` at resume; wave-2 N-vent spawns at resume+0/30/… (relative dues).
- `PhaseStateMachine_Wave2CompletionParksTending`: same shape at the wave-2 completion tick (empirical: 738; last east cinderling leaks 519+219).
- `PhaseStateMachine_SapOnlyWave5CompletesOnSapGate_LockedUntilTendingReady`: construct the run, `BeginWave()`, drive to wave-4 completion → Tending (Victory deferred by Cycle 5 — pin the *current* table-driven behavior first, tighten in Cycle 5). Set `LastRewardedWave = 4`, force wave to 5 via the same path the sim uses (or `Ready()`-driven after Cycle 5 makes it reachable: waves 1–4 park, Ready advances; assert the full chain 1→2→3→4→Tending→Ready→5). Wave 5 is sap-only: no spawn queues; while Tending, advance does nothing (frozen) and the sap gate does NOT fire (parked lock); on `Ready()` → Combat wave 5; set `SapLevel >= WaveSapRewards[5]` (54 per data/waves/heartwood.json) and advance → wave completes → Tending, `LastRewardedWave == 5`, reward granted once. Then Ready → wave 6 armed.
- `PhaseStateMachine_ScoutingFrozen_TendingFrozen_VictoryFrozen`: Scouting run — plant nothing, `Advance` 600 ticks: `Tick` stays 0, no spawns. Tending (from the wave-1 park): `Tick` frozen across 600 advances, `SapLevel` frozen (trickle strict-Combat), wallet frozen, no rot spread. Victory: drive to wave-4 completion (Cycle 1: table-driven auto-advance to wave 5 terminal — pin whatever the current terminal shape is; Cycle 5 rewrites to `Phase = Victory`), then `Advance`: frozen, and SapLevel ≤ 0 does NOT flip to Defeat from Victory.
- `PhaseStateMachine_Wave4CompletionVictoryIsTableDriven`: after Cycle 5's implementation, wave-4 completion → `Phase == Victory` (not Tending); frozen; no wave 5 armed.
- `PhaseStateMachine_OverfeedCounterResetsAtTendingEntry`: feed a seedling during Combat until `CompostFedThisPhase == 39` (one short of the 40 threshold, data/fertility.json), reach wave-1 completion → Tending: assert `CompostFedThisPhase == 0`. Feed once in Tending (garden tile, `CompostFedThisPhase == 1`), drive to wave-1 completion → Tending again (wave 2): assert `CompostFedThisPhase == 0` on entry, and the latch is fresh (feeding to 40 in the new Tending triggers `OverfeedTriggered` again).

### Cycle 2 — GREEN: transitions, freeze, park (ACs 1–5, 7) + mechanical rework

Production changes (all in `src/Bloomfall.Sim` — zero Godot refs):

- `Core/Sim.cs`:
  - `public void BeginWave()` → `State.Phase = RunPhase.Combat`.
  - `public void Ready()` → `State.Wave++; State.WaveActiveSinceTick = Tick; State.Phase = RunPhase.Combat;` (arms the next wave relative-dues; works for sap-only waves too — `WaveActiveSinceTick` is just the gate anchor).
  - `Advance`/`Step` early-return unless `State.Phase == RunPhase.Combat` (Scouting/Tending/Victory/Defeat all frozen; the existing Defeat early-return subsumes). Tick does not advance while frozen.
  - Step 5b: on script-wave completion (spawn queue drained + no live enemies from that wave): grant reward (existing `GrantWaveReward` + `LastRewardedWave` one-shot gate), then **park**: `State.Phase = RunPhase.Tending`; set `State.CompostFedThisPhase = 0` (over-feed reset, AC 7); do NOT `Wave++` here — wave N+1 arms only via `Ready()`. Wave-4 terminal → `State.Phase = RunPhase.Victory` (table-driven: `Script.HasWave(wave + 1) == false` — no hardcoded `wave == 11`; M3-002 adds wave 12 to the table and the check extends for free).
  - Sap-only completion (waves 5–11, `Script.TryGetActive(wave) == false`): on `SapLevel >= WaveSapRewards[wave]` while in Combat and not yet rewarded (`LastRewardedWave < wave`): grant reward, park Tending, reset `CompostFedThisPhase`. While Tending, the step-5b freeze (no advance) keeps the gate inert; on `Ready()` → Combat, the gate re-evaluates against the armed wave.
- `Run.cs`: constructor already leaves `Phase` at its `RunState` default (Scouting — verified: Run.cs sets no Phase; `RunState.Phase` defaults to Scouting), so fresh runs start Scouting with no change needed (AC 1). `sim.State.Wave = 1` stays (the armed wave number; wave 1 activates on `BeginWave`).
- `Core/RunState.cs`: no new fields needed (`CompostFedThisPhase` already exists and is serializable). Keep it that way — no transient state (AC 10).

Mechanical rework (same cycle, because the freeze breaks them):

- `WaveScriptTests.MakeWaveRun` / `DeterminismTests.MakeRun` / `WaveOneLoopTests.MakeWaveOneRun` / `RotBloomTests`, `CorpsePileTests`, `CorruptorPoisonTests`, `ToolBeltTests`, `HarvestSourceTests`, `SapTrickleTests`-style harnesses: keep `Phase = Combat` (they already set it) but where a test drives past a wave completion it must now drive through the park: add a tiny helper in each file — `static void ParkToCombat(Run run) { while (run.Sim.State.Phase == RunPhase.Tending) run.Sim.Ready(); }` — or drive wave-by-wave with explicit `Ready()` between waves. Update the back-to-back timeline pins in `WaveScriptTests` (M2-003 AC 6) to the park shape: wave-1 completes at 309 → Tending → `Ready()` → wave 2 activates at the Ready tick → N dues land at Ready+0/30/…; keep the march-duration pins (they're phase-relative now, unchanged).
- `EnemyMarchTests`: set `Phase = Combat` in its harness (it drives ticks; Scouting default would freeze it). Its Scouting/Defeat assertions (lines ~152–161) stay valid.
- `ClickToPlantTests`, `HudLabelTests`, `ViewSyncEntityTests` (Game.Tests): already set Combat; verify they still pass (they should — Combat behavior is unchanged).

Verify: `dotnet test tests/Bloomfall.Sim.Tests` green; `dotnet test tests/Bloomfall.Game.Tests` green; `dotnet build BLOOMFALL.sln` clean.

### Cycle 3 — RED+GREEN: Run starts Scouting; Boot auto-BeginWave (AC 11 boot half)

- RED: `PhaseStateMachineTests.cs`: `PhaseStateMachine_FreshRunStartsScouting` — `new Run(seed: 1234, dataRoot: GoldenDataDir)` → `State.Phase == Scouting`, `Wave == 1`, frozen (`Advance` 60 → Tick 0).
- GREEN: `Run.cs` constructor (done in Cycle 2 if not already) — assert default `RunState.Phase` is Scouting (check `RunState.cs` default; if it defaults to Combat, change the field default).
- `src/Bloomfall.Game/Scenes/Boot.cs`: `_Ready` calls `_run.Sim.BeginWave()` once after constructing the Run (replaces the hard-kick `State.Phase = Combat; State.Wave = 1`). Keep `_lastSeenWave = 1` + the `State.Wave` change-watcher in `_Process` (the wave-advance hint beat survives the rework — it watches `State.Wave`, not the phase kick). The `Bloomfall sim tick` log keeps flowing during Combat (the freeze means it goes quiet during Tending — that's correct and is the step-6b mechanical check).

Verify: both test projects green; headless smoke `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` — boot, `Bloomfall sim tick` log appears, run starts Scouting then auto-BeginWave → Combat. (SyncData before any Godot run; stale-assembly checklist per AGENTS.md.)

### Cycle 4 — RED+GREEN: Ready command seam + phase-gate matrix (AC 6)

- `src/Bloomfall.Sim/Core/GameCommandReady.cs` (new file, mirrors `GameCommandPlantOrganism` shape): `public readonly record struct GameCommandReady();` + `public enum ReadyRejection { None, PhaseIllegal }` + `public readonly record struct ReadyOutcome(bool Ok, ReadyRejection Rejected, string? Detail)`. Detail names the phase: `"Ready illegal in phase {phase} (Tending only)"`.
- `Sim.ReadyCommand(GameCommandReady)` → validates `State.Phase == RunPhase.Tending` else `ReadyOutcome(false, ReadyRejection.PhaseIllegal, detail)`; on Tending: the transition (arm next wave + Combat) and `ReadyOutcome(true, None, null)`. Keep `Sim.Ready()` as the internal transition used by step 5b/Boot; the command wraps it.
- RED tests (`PhaseStateMachineTests.cs`): `PhaseStateMachine_CommandMatrix_AcrossPhases` — for each phase × command (Plant/Harvest/UseTool/Prune/Feed/Ready): assert the exact matrix from story-plan (Plant/Harvest/UseTool/Prune/Feed legal Combat+Tending, `PhaseIllegal` in Scouting/Victory; Ready legal Tending-only, `PhaseIllegal` in Scouting/Combat/Victory). Rejection `Detail` names the phase.
- GREEN: the seam + gate wiring (command seams already gate Combat+Tending; add the Scouting/Victory `PhaseIllegal` branch if missing, and the Ready gate).

Verify: `dotnet test tests/Bloomfall.Sim.Tests` green.

### Cycle 5 — RED+GREEN: Victory table-driven + sap-only waves (ACs 3, 5)

- RED: `PhaseStateMachineTests.cs`: `PhaseStateMachine_Wave4CompletionVictoryIsTableDriven` (tighten the Cycle-1 pin): wave-4 completion → `Phase == Victory`, frozen, no wave 5. `PhaseStateMachine_SapOnlyWave5CompletesOnSapGate_LockedUntilTendingReady` (full chain from a fresh run): BeginWave → wave 1 park → Ready → wave 2 park → Ready → wave 3 park → Ready → wave 4 park → Ready → wave 5 (sap-only) → Combat → set SapLevel ≥ 54 → advance → wave-5 completes (reward 54 granted once, `LastRewardedWave == 5`) → Tending → Ready → wave 6 armed. Assert `WaveSapRewards` covers waves 5–11 (30/35/40/45 then 54–90 per data/waves/heartwood.json).
- GREEN: step-5b Victory branch (`Script.HasWave(wave + 1) == false` → Victory) and the sap-only completion path (already sketched in Cycle 2; this cycle makes it reachable end-to-end and pins the one-shot `LastRewardedWave` gate so wave 5 can't re-complete).

Verify: `dotnet test tests/Bloomfall.Sim.Tests` green.

### Cycle 6 — RED+GREEN: over-feed latch semantics (ACs 7, 8)

- RED: `PhaseStateMachineTests.cs`: `PhaseStateMachine_OverfeedCounterResetsAtTendingEntry` (Cycle 1 stub already pins entry-reset; extend to the latch trigger: feed to threshold in a Tending phase → `OverfeedTriggered`, then park → fresh latch). `PhaseStateMachine_CombatFeedingNeverCountsTowardTendingLatch`: drive Combat feeding to `CompostFedThisPhase == 39`, complete wave 1 → Tending: assert `CompostFedThisPhase == 0` on entry (Combat feeds never counted toward the Tending latch — they were zeroed at park); feed once in Tending → `CompostFedThisPhase == 1`; complete wave 2 → Tending: `CompostFedThisPhase == 0` again.
- GREEN: the park-time `CompostFedThisPhase = 0` (Cycle 2) + the latch trigger in `Sim.FeedSickledGrowth` (already exists; verify the threshold reads `data/fertility.json` `overfeed_trigger_compost_per_tending_phase: 40`, not a hardcoded 40).

Verify: `dotnet test tests/Bloomfall.Sim.Tests` green.

### Cycle 7 — RED+GREEN: Ready preview (AC 9)

- RED: `PhaseStateMachineTests.cs`: `PhaseStateMachine_ReadyPreview_Wave1AndWave4` — from a fresh run, `Ready()`-preview wave 1: 6 × cinderling, vent_north, reward +30. Drive to wave-4 park, preview wave 4: 8 × cinderling + 3 × corruptor, vent_east, `pressure: true`, reward +45. Preview waves 5–11: empty vent list, no failure (the preview record tolerates missing `vents_by_wave` entries). Preview is pure: calling it doesn't mutate `RunState`, doesn't tick RNG (assert `Tick`/wallets/entities unchanged after preview).
- GREEN: parse `vents_by_wave` in `Run.cs` (currently unparsed — story-plan touchpoint). Add a `WavePreview` record (wave number, enemy counts by id, vent list, sap reward, pressure flag) in `Bloomfall.Sim/Waves/` or `Core/`; expose `Sim.PreviewNextWave()` (or a `WaveScript`/`Run` method) reading the wave table + `vents_by_wave` + `WaveSapRewards`. Pure read — no RNG, no mutation.
- Boot/HUD wiring (Game side): `Hud.cs` — add a phase label (extend `HudLabels.Format` to include phase; keep the cached-change assignment pattern). The Ready preview surfaces in the Tending UI in step 6b's scripted walk (AC 11); the sim-side record is what's pinned here.

Verify: both test projects green (`HudLabelTests` extended for the phase label).

### Cycle 8 — RED+GREEN: determinism + HUD phase (ACs 10, 11)

- RED: `DeterminismTests.cs`: `Determinism_TwoRunsWithTransitions_IdenticalState` — two runs, same seed (1234), identical command + transition sequence (BeginWave, drive to wave-1 completion, Ready, drive to wave-2 completion, Ready, … through wave 4 → Victory; intersperse a Feed and a Plant at fixed ticks). Assert identical `Tick`, `Phase`, `Wave`, `LastRewardedWave`, `WaveActiveSinceTick`, wallets, and entity state at the end and at sampled ticks. No new RNG streams; `RunState` stays fully serializable (no transient fields added).
- GREEN: verify no hidden state (the park/Ready transitions use only existing serializable fields).
- `HudLabelTests.cs`: `HudLabels_Format_IncludesPhase` (pure formatting — phase string in the tuple) + `Hud_PhaseLabelUpdatesOnTransition` (Node2D-free if possible; if the Hud test needs the scene tree, keep it in Game.Tests where the Node2D harness already exists).
- Rework `Determinism_TwoRunsWaves1To4_IdenticalState` for the park shape (drive through Tending parks with `Ready()` between waves; keep the wave-4 terminal pin, now `Phase == Victory`).

Verify: both test projects green; `dotnet build BLOOMFALL.sln` clean.

### Cycle 9 — Final verification + headless smoke

1. `dotnet build BLOOMFALL.sln` — clean.
2. `dotnet test tests/Bloomfall.Sim.Tests` — green.
3. `dotnet test tests/Bloomfall.Game.Tests` — green.
4. `dotnet run --project tools/SyncData` (copies data/ → src/Bloomfall.Game/res/data).
5. Headless smoke: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` — boot, `Bloomfall sim tick` log flows during Combat, goes quiet in Tending parks (the freeze), resumes on the auto-BeginWave/Ready path. Kill after a few seconds.
6. Stale-assembly checklist (AGENTS.md): SyncData → build → restart/reload Godot editor before any GUI run.

## Verification commands

```
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests
dotnet run --project tools/SyncData
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .
```

## Branch

`sdlc/M3-001-phase-state-machine` (created from current main at Cycle 0).

## Out of scope (deferred, per story-plan)

- **M3-002** WaveDirector + wave 12+ table population (`data/waves/heartwood.json` stays read-only here except the `vents_by_wave` parse — the file already carries waves 5–11 and `vents_by_wave`; M3-002 populates/edits the wave content, this story only reads it).
- **M3-003** run snapshot/checkpoint/mercy.
- **M3-005** dreams.
- **M4-002** bench grafting.
- **M5** ferals.
- No season data (Eternal Summer fixed — AC 9).
- No new RNG streams (AC 10 — determinism rides existing seeded streams).

## Risks & fallbacks

1. **Test-harness freeze breakage.** The Combat-only freeze silently breaks any test that drives ticks without setting `Phase = Combat` (Scouting default). Mitigation: Cycle 2 greps every `new Run(`/`new Sim(` harness (the 55 `RunPhase.` matches + 37 constructor sites found during grounding) and sets Combat or drives through parks. Fallback: if a harness is missed, its failure names the file — fix in the same cycle.
2. **Empirical pin drift.** Park ticks (309/738/…) shift when the freeze changes when ticks count. Mitigation: pin measured values, not predictions (M2-002 lesson) — re-measure after Cycle 2 and update the WaveScriptTests timeline in the same cycle.
3. **Sap-only completion vs. trickle.** Trickle is strict-Combat (step 7), so a parked Tending can't accidentally trip the sap gate; the gate is inert while frozen. Mitigation: `PhaseStateMachine_SapOnlyWave5CompletesOnSapGate_LockedUntilTendingReady` pins the parked lock explicitly.
4. **`WaveActiveSinceTick` on Ready.** Arming the next wave sets `WaveActiveSinceTick = Tick` at resume; relative dues (due 0 releases the tick after activation) must hold for sap-only waves too (they have no queues, but the anchor is still set). Mitigation: AC 2/3 tests assert the anchor and the first spawn/gate tick.
5. **Victory table-driven vs. hardcoded 11.** No `wave == 11` literal; the check is `Script.HasWave(wave + 1)`. M3-002 adding wave 12 extends it for free. Mitigation: `PhaseStateMachine_Wave4CompletionVictoryIsTableDriven` pins the table-driven behavior.
6. **Boot auto-BeginWave double-kick.** Boot must call `BeginWave()` exactly once in `_Ready`; the `_Process` wave-watcher must not re-kick. Mitigation: Cycle 3 headless smoke pins a single Scouting→Combat transition in the log.
7. **Stale Godot assembly.** #1 cause of false GUI verdicts (AGENTS.md). Mitigation: Cycle 9 runs the SyncData → build → reload → run checklist before the headless smoke and any GUI walk.