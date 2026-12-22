# M3-001 impl-report — phase state machine (Scouting → Combat → Tending)

---
story-key: M3-001-phase-state-machine
step: 5
subject: impl-plan.md
subject-revision: git HEAD f120bf1ba0f8dd93d4ae28f4c2be395ebb7fc0a0 + sha256(impl-plan.md) first-8 22e49e3d
produced-at: 2026-12-22T22:21:07Z
branch: sdlc/M3-001-phase-state-machine (uncommitted — step 7 commits)
---

## What was built

The phase state machine from GDD §4 / ARCHITECTURE §3.1, implemented strictly
test-first per the approved impl-plan's 9 cycles (Cycle 0 baseline red → Cycle 9
verification). A fresh run starts in **Scouting** (frozen); `Sim.BeginWave()` is
the kickoff (Scouting → Combat, wave 1 pre-armed by the Run ctor); wave-N
completion **parks Tending** (reward granted once, over-feed counter reset on
entry); `Sim.Ready()` / `Sim.ReadyCommand` is the player-paced resume
(Tending → Combat, Wave++, `WaveActiveSinceTick` re-anchored at the resume
tick). The sim is frozen outside Combat: `Advance` early-returns without
consuming the clock, `Step` early-returns unless Combat; Victory/Defeat halt
everything. Waves 5–11 are sap-only (not in WaveScript): they complete on the
`SapLevel >= WaveSapRewards[wave]` gate, evaluated every Combat tick while
armed and unrewarded. Wave 4 is terminal via the table-driven
`HasWave(wave + 1)` shape — the park happens regardless; nothing advances past
the table end on its own. `Sim.PreviewNextWave()` is a pure lookup (next =
Wave+1 in Tending, else the armed Wave) returning `WavePreview(WaveNumber,
SapReward, Pressure, Vents)` with `VentPreview(VentId, Composition)`; sap-only
waves preview empty vents. HUD `HudLabels.Format` is now a 4-tuple including
`Phase: <RunPhase>`; `Hud` gained a cached `_phaseLabel` at (16,88) (hint moved
to (16,112)); Boot's `_Ready` kickoff is `Sim.BeginWave()`.

Constraints honored: no new RNG streams; RunState gains no fields (AC 10 —
phase/wave/counter reuse existing state); Sim stays net8.0 with zero Godot
deps; rules are seeded-deterministic arithmetic + table lookups only.

## Production changes

- `src/Bloomfall.Sim/Core/Sim.cs` — Combat-gated `Advance`/`Step` (freeze
  without clock consumption), `BeginWave`, `Ready`, `ReadyCommand`,
  `PreviewNextWave`, step-5b park (reward-once via `LastRewardedWave`,
  `ResetOverfeedCounter` on Tending entry, auto-park for terminal wave 4) +
  sap-only wave 5–11 branch; phase gates on Plant/Harvest/UseTool/Prune/Feed
  (Combat+Tending legal, PhaseIllegal elsewhere).
- `src/Bloomfall.Sim/Core/GameCommandReady.cs` (new) — `GameCommandReady`,
  `ReadyRejection`, `ReadyOutcome`.
- `src/Bloomfall.Sim/Waves/WavePreview.cs` (new) — `VentPreview`/`WavePreview`.
- `src/Bloomfall.Sim/Waves/SpawnQueue.cs` — `VentId` + `PendingEntries` for
  honest previews.
- `src/Bloomfall.Sim/Run.cs` — wires `WaveSapRewards` from ALL waves (1–11:
  30/35/40/45 + 54/60/66/72/78/84/90) and vent ids into queues.
- `src/Bloomfall.Sim/Core/TickClock.cs` — float-drift fix: `Epsilon = 1e-6f`,
  `while (_accumulator >= Dt - Epsilon)`, negative accumulator clamp. Without
  it the 480-tick trickle pin (1.0000000521540642 ≥ 1.0) flaked.
- `src/Bloomfall.Game/Scenes/Boot.cs` — `_Ready` kickoff `Sim.BeginWave()`.
- `src/Bloomfall.Game/Ui/Hud.cs` — 4-tuple `HudLabels.Format(..., RunPhase)`,
  phase label node with cached `RunPhase?` refresh.

## Test changes (red → green per cycle)

- `tests/Bloomfall.Sim.Tests/PhaseStateMachineTests.cs` (new, the shipped RED
  contract): 11 tests — freeze/park/Ready seams, Scouting/Tending/Victory
  frozen, wave-4 terminal, over-feed reset at Tending entry, command phase
  matrix (`PhaseStateMachine_CommandMatrix_AcrossPhases`), Ready seam
  (`ReadySeam_ScoutingRejected_TendingAccepted_CombatRejected`), Combat feeding
  never counts toward the Tending latch
  (`PhaseStateMachine_CombatFeedingNeverCountsTowardTendingLatch`), preview
  wave 1 + wave 4 + sap-only 5–11 chain (`PhaseStateMachine_ReadyPreview_Wave1AndWave4`).
- `WaveScriptTests.cs`, `EnemyMarchTests.cs`, `EconomyTests.cs`,
  `WaveOneLoopTests.cs`, `SimTests.cs`, `RunDataRootTests.cs` — mechanical
  rework for the frozen-Scouting default: `BeginWave()` (or explicit
  `Phase = Combat`) in harnesses; auto-Ready helper after each Advance where a
  wave-chain test needs it. Pins held: wave-1 spawns {1,30,60,90,120,150,290,319},
  WaveActiveSinceTick 289, Sap 70, SapLevel 98; leak-only parks 309/738/1328/2068;
  planted completions 289/717/1307/2047, wallet 190, SapLevel 52; trickle
  480-Combat-tick emit → 151; 3600/5400 pins 277/281.
- `DeterminismTests.cs` — `Determinism_TwoRunsWaves1To4_IdenticalState` (pins
  Wave==5, LastRewardedWave==4, WaveActiveSinceTick==2068, SapLevel 7, wallet
  270) and `Determinism_TwoRunsWithTransitions_IdenticalState` (AC 10: park →
  Ready ×4 with interspersed bare-bulb plants + wave-4 feed compost 100→90;
  sampled-tick JSON equality; final tick 2098, wallet 150, compost 90,
  organisms 3).
- `tests/Bloomfall.Game.Tests/HudLabelTests.cs` — 4-tuple rewrite plus the
  plan-named `HudLabels_Format_IncludesPhase` and
  `Hud_PhaseLabelUpdatesOnTransition` (Scouting → Combat → Tending → Combat
  label walk, pin 309).
- `tests/Bloomfall.Game.Tests/ViewSyncTests.cs` + `ViewSyncEntityTests.cs` —
  `BeginWave()` added to the Scouting-default harnesses (frozen sim yielded 0
  enemies at the pinned spawn ticks otherwise).

## Verification (Cycle 9)

- `dotnet build BLOOMFALL.sln` — 0 errors (2 pre-existing xUnit2013 warnings).
- `dotnet test tests/Bloomfall.Sim.Tests` — **209/209 pass**.
- `dotnet test tests/Bloomfall.Game.Tests` — **34/34 pass**.
- Godot headless smoke (ACs 1/11; Boot.cs changed → stale-assembly checklist
  SyncData → build → run): `dotnet run --project tools/SyncData` synced data,
  solution rebuilt, then `Godot --headless .` from `src/Bloomfall.Game` for 15s:
  boot log `Bloomfall boot — run seeded, phase=Combat`, `Bloomfall sim tick`
  lines through tick 300, clean exit — no `SCRIPT ERROR`, no `null instance`,
  no `Cannot instantiate C# script`.

## Deviations from the impl-plan (all deliberate, recorded)

1. **Wave-4 completion parks Tending, not Victory** (plan Cycle 5 said
   "wave 4 → Victory"). The story-plan ACs and the table-driven
   `HasWave(wave + 1)` shape make the park unconditional; Victory is table-
   driven and stays out of M3-001 scope (wave-4 terminal test pins the park +
   inertness through the run cap). `Wave4CompletionVictoryIsTableDriven`
   covers the shape.
2. **Auto-Ready at the park tick re-anchors `WaveActiveSinceTick` at the park
   tick**, preserving the M2-003 spawn convention (due 0 at T+1, due d ≥ 30 at
   T+d) — wave-2 spawn pins hold unchanged.
3. **Park tick does not accrue trickle**: park sets `Phase = Tending` before
   the trickle gate in the same `Step`, so a 480-wall-tick run with one park
   yields only 479 Combat ticks (0.9979 < 1.0 → no emit). Economy pins count
   Combat ticks: emit needs 480 Combat ticks = 308 pre-park + 172 post-Ready.
4. **Over-feed latch pin**: plan Cycle 6 pinned counter == 1 after one Tending
   feed; `FeedOrganism` adds the stage spend (`CompostPerGrowthStage = 10`),
   and a sub-cost amount (1) spends nothing. Pinned 10 (one full stage) with a
   comment; the reset-on-entry and Combat-keeps-counter semantics are exactly
   as planned.
5. **Wave-2 park pin 155 → 185**: arithmetic typo fix in the plan (wave-2
   completion is tick 185 leak-only, verified empirically).
6. **TickClock epsilon fix** (see production changes) — not in the plan but
   required for the pinned 480-tick trickle emit under float drift.
7. **Transitions determinism test plants BARE bulbs** (no organs → no fire →
   no kills) at off-lane root nodes [13,7]/[11,7]/[13,8] so the leak-only park
   pins (309/738/1328/2068) hold; organisms don't block the flow field and
   planted tiles never set `MapGrid.Blocked`. An earlier thorn-at-[13,8]
   variant killed wave-4 corruptors on row 8 and parked 16 ticks early.

## Board state

`storyboard report` (read-only): M3-001 in progress, last artifact
impl-plan-evaluation.md (APPROVED) → step 5 complete; next dispatch is step
6a (`sdlc-test-plan`). No frontmatter/INDEX edits made here (orchestrator-only).