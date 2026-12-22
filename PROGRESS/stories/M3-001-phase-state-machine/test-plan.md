---
story-key: M3-001-phase-state-machine
step: 6a
subject: story-plan.md + impl-plan.md + impl-report.md
subject-revision: f120bf1 + 4517d636 + 22e49e3d + cb01f727
produced-at: 2026-12-22 22:29
---

# Manual Test Plan: M3-001-phase-state-machine

Step 6b executes this plan against the story's working tree. ACs are the
approved ones from `story-plan.md` (11 ACs), not the draft in `story.md`.
Empirical pins quoted below come from `impl-report.md` (seed 1234 harness):
leak-only wave parks 309/738/1328/2068 (waves 1–4), planted completions
289/717/1307/2047 (wallet 190, SapLevel 52), wave-2 leak-only park 185,
wave-1 spawns {1,30,60,90,120,150,290,319} with WaveActiveSinceTick 289 /
Sap 70 / SapLevel 98 (planted), determinism finals (waves 1–4: Wave==5,
LastRewardedWave==4, WaveActiveSinceTick==2068, SapLevel 7, wallet 270;
transitions run: tick 2098, wallet 150, compost 90, organisms 3).

## Environment contract

- **Branch/commit:** `sdlc/M3-001-phase-state-machine` at HEAD `f120bf1`
  (= `main`). All story changes are **uncommitted in the working tree**
  (step-5 contract; step 7 commits). QA runs against the working tree —
  verify before each case batch: `git rev-parse --short HEAD` = `f120bf1`
  and `git status --porcelain` non-empty (expected).
- **Stale-assembly checklist (mandatory before any run verdict, AGENTS.md AC 3):**
  1. `dotnet run --project tools/SyncData` (copies `data/` → `src/Bloomfall.Game/res/data`),
  2. `dotnet build BLOOMFALL.sln`,
  3. fresh run — for GUI cases additionally restart the Godot editor or
     Build → Reload Current Project. A stale in-memory assembly invalidates any verdict.
- **Seeds:** 1234 everywhere — hardcoded in `PhaseStateMachineTests`,
  `DeterminismTests`, `WaveScriptTests`, `WaveOneLoopTests` harnesses and in
  `Boot._Ready`. The sim is seeded and deterministic; every case is re-runnable
  with identical results. Record the seed in each evidence file.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
  Headless smoke: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .`
  under a ~15 s kill (background + `sleep 15; kill`); timeout-kill exit 124/143
  is an accepted equivalent, the log content is the verdict.
- **Harness availability:** BACKLOG-005 (`--qa-script`, `--qa-screenshot`,
  `dump-state`) is **not implemented** (story `todo`). Every case below uses
  current tooling only: `dotnet test --filter` probes of the pure core, headless
  smoke log greps, scripted `RunState` pins via the existing xunit suites, and
  plain commands (`git`, `grep`, `screencapture`). Test names are compact, so
  `--filter "FullyQualifiedName~ClassName_Method"` works verbatim.
- **Evidence:** `PROGRESS/shared/M3-001-phase-state-machine/evidence/TC-NN.<suffix>`
  (directory does not exist yet — step 6b creates it).
- **Expected baseline (from impl-report Cycle 9, re-verified here):** build
  0 errors (2 pre-existing xUnit2013 warnings accepted); Sim.Tests **209/209**,
  Game.Tests **34/34**; headless boot line `Bloomfall boot — run seeded, phase=Combat`.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 | headless | seed 1234; working tree at `f120bf1` | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PhaseStateMachine_ScoutingBeginWaveEntersCombat_TendingFrozen"` | Test passes. Pins: fresh run `Phase == Scouting`, `Tick == 0` after `Advance(10f)` with no enemies; `BeginWave()` → `Phase == Combat`, `Wave == 1`; leak-only wave 1 parks at tick **309** with `Wave` still 1 and `LastRewardedWave == 1`; Ready → `Wave == 2`, `WaveActiveSinceTick == 309`; first wave-2 cinderling releases at tick 310 (due 0 at T+1). Exit code 0. | TC-01.log |
| TC-02 | AC 2 | headless | seed 1234; TC-01 preconditions | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PhaseStateMachine_Wave1CompletionParksTending_ReadyArmsWave2\|FullyQualifiedName~PhaseStateMachine_Wave2CompletionParksTending\|FullyQualifiedName~WaveScript_RewardsOnceEach"` | Tests pass. Wave completion **parks Tending** (no auto `Wave++` inside the tick); `sap_reward` granted **exactly once** via the `LastRewardedWave` one-shot gate (wave 1: +30; wave 2 parks at tick **185** leak-only). Both tests exit 0. | TC-02.log |
| TC-03 | AC 3 | headless | seed 1234 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~ReadySeam_ScoutingRejected_TendingAccepted_CombatRejected"` | Test passes. `Ready` in **Scouting** → `PhaseIllegal` rejection with detail naming the phase; in **Combat** → `PhaseIllegal`; in **Tending** → accepted: `Wave++`, `WaveActiveSinceTick` re-anchored at the resume tick, `Phase == Combat`. Exit code 0. | TC-03.log |
| TC-04 | AC 3, AC 5 | headless | seed 1234 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PhaseStateMachine_Wave4CompletionVictoryIsTableDriven\|FullyQualifiedName~PhaseStateMachine_SapOnlyWave5CompletesOnSapGate_LockedUntilTendingReady\|FullyQualifiedName~PhaseStateMachine_ReadyPreview_Wave1AndWave4"` | Tests pass. Wave-4 completion **parks Tending** (impl-report deviation 1: park is unconditional via table-driven `HasWave(wave + 1)`; Victory stays table-driven/out of scope); nothing advances past the table end on its own. Sap-only wave 5 (not in WaveScript) completes on the `SapLevel >= WaveSapRewards[5]` gate (SapLevel ≥ 54) on a Combat tick while armed and unrewarded: **+54 granted once**, `Phase == Tending`. Ready-preview chain waves 1→4 holds. All exit 0. | TC-04.log |
| TC-05 | AC 4 | headless | seed 1234 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PhaseStateMachine_ScoutingFrozen_TendingFrozen_VictoryFrozen\|FullyQualifiedName~Trickle_ScoutingAndTending_ZeroAccrual\|FullyQualifiedName~Trickle_AccumulatorPreservedAcrossFreeze"` | Tests pass. Non-Combat phases (`Scouting`, `Tending`, `Victory`) are frozen: repeated `Advance` leaves `Tick` unchanged, Sap trickle silent (zero accrual), corpse decay/rot thresholds silent, tool cooldowns silent, status durations silent; the trickle accumulator is **preserved** across a freeze (no drift). Exit code 0. | TC-05.log |
| TC-06 | AC 7 | headless | seed 1234 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Cooldowns_TickOnlyInCombat\|FullyQualifiedName~PhaseStateMachine_CommandMatrix_AcrossPhases"` | Tests pass. Tool cooldowns (sickle 10 s / prune shears 15 s per `data/tools.json`) tick **Combat-only**: spend a cooldown in Combat, park Tending, advance time → cooldown value unchanged; Ready → countdown resumes from the frozen value (TC-05 freeze pins cover the transition seam). Exit code 0. | TC-06.log |
| TC-07 | AC 6 | headless | seed 1234 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PhaseStateMachine_CommandMatrix_AcrossPhases\|FullyQualifiedName~Harvest_PhaseGate_ScoutingAndVictoryDefeatRejected"` | Tests pass. Matrix sweep: PlantOrganism/HarvestCorpsePile/UseTool/PruneOrganism/FeedOrganism legal in **Combat ✓ Tending ✓**, rejected `PhaseIllegal` in Scouting (and Victory/Defeat for Harvest); Ready legal **Tending only**. Every off-matrix rejection carries the command's `PhaseIllegal` with a detail message naming the phase. Phase gate stays validation step (1). Exit code 0. | TC-07.log |
| TC-08 | AC 8 | headless | seed 1234 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PhaseStateMachine_OverfeedCounterResetsAtTendingEntry\|FullyQualifiedName~PhaseStateMachine_CombatFeedingNeverCountsTowardTendingLatch"` | Tests pass. Entering Tending calls `ResetOverfeedCounter()`: `CompostFedThisPhase == 0`, `OverfeedTriggered == false` (fresh latch per Tending phase, threshold >40 Compost per `data/fertility.json`). Feeding >40 Compost in one Tending phase trips the latch (per-stage spend 10 pinned, impl-report deviation 4); **Combat feeding never counts** toward the Tending latch. Exit code 0. | TC-08.log |
| TC-09 | AC 9 | headless | seed 1234 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PhaseStateMachine_ReadyPreview_Wave1AndWave4"` | Test passes. `Sim.PreviewNextWave()` is a pure lookup returning `WavePreview(WaveNumber, SapReward, Pressure, Vents)`: wave 1 = **6 × cinderling, vent_north, +30**; wave 4 = **8 × cinderling + 3 × corruptor, vent_east, Pressure true, +45**; in Tending it previews `Wave + 1`, else the armed wave; sap-only waves 5–11 preview **empty vents** (no failure on missing vent data). Preview mutates nothing: `Phase`/`Wave`/`Tick` unchanged across the call. Exit code 0. | TC-09.log |
| TC-10 | AC 10 | headless | seed 1234 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Determinism_TwoRunsWaves1To4_IdenticalState\|FullyQualifiedName~Determinism_TwoRunsWithTransitions_IdenticalState\|FullyQualifiedName~RunState_SerializesAndRoundTrips"` | Tests pass. Same seed + identical command/transition sequence → identical `Tick`/`Phase`/`Wave`/wallets/entity state (sampled-tick JSON equality). Pins: waves 1–4 run → Wave==5, LastRewardedWave==4, WaveActiveSinceTick==2068, SapLevel 7, wallet 270; transitions run (park → Ready ×4 with interspersed bare-bulb plants + wave-4 feed compost 100→90) → final tick 2098, wallet 150, compost 90, organisms 3. `RunState` round-trips (serializable; no new fields added). Exit code 0. | TC-10.log |
| TC-11 | AC 2/3/4 regression | headless | seed 1234 | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveScript_Waves1To4_ExactSpawns\|FullyQualifiedName~WaveScript_WaveProgression\|FullyQualifiedName~WaveScript_Wave4Terminal\|FullyQualifiedName~WaveOne_FullPlaythrough_Pinned\|FullyQualifiedName~Trickle_EmitsExactlyOneSapEvery480Ticks\|FullyQualifiedName~Trickle_3600Ticks_Yields7Sap\|FullyQualifiedName~Trickle_5400Ticks_Yields11Sap"` | Regression on the reworked blast radius (back-to-back wave pin retired → Ready-driven chain; TickClock epsilon fix). Pins hold: wave-1 spawns {1,30,60,90,120,150,290,319}; leak-only parks 309/738/1328/2068; planted completion 289 (WaveActiveSinceTick 289, Sap 70, SapLevel 98); wave-4 terminal; trickle emits exactly 1 sap per 480 **Combat** ticks, 3600 ticks → 7 sap, 5400 ticks → 11 sap (wallet pins 277/281 per impl-report). All exit 0. | TC-11.log |
| TC-12 | all (suite) | headless | working tree; stale-assembly checklist steps 1–2 done | `dotnet build BLOOMFALL.sln && dotnet test tests/Bloomfall.Sim.Tests && dotnet test tests/Bloomfall.Game.Tests` | Build: 0 errors (2 pre-existing xUnit2013 warnings accepted). Sim.Tests **209/209 pass**, Game.Tests **34/34 pass** (incl. `HudLabels_Format_IncludesPhase`, `Hud_PhaseLabelUpdatesOnTransition`, ViewSync `BeginWave()` harnesses). Exit codes 0. | TC-12.log |
| TC-13 | AC 11 | headless | stale-assembly checklist steps 1–3 done (SyncData → build → fresh run); seed 1234 (Boot default) | `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` under a 15 s kill; then grep the captured log | Log contains `Bloomfall boot — run seeded, phase=Combat` (Boot kickoff is `Sim.BeginWave()` — sim owns the transition, no direct `Phase` set); `Bloomfall sim tick` lines present through tick ≥ 300 (CI godot-boot preserved); **no** `SCRIPT ERROR`, `null instance`, or `Cannot instantiate C# script`. Wave 1 leak-only parks at tick 309 → tick lines go quiet during the Tending park (no new tick lines after the park crossing). Exit 124/143 (timeout kill) accepted; log content is the verdict. | TC-13.log |
| TC-14 | AC 11 | gui | stale-assembly checklist fully done (incl. editor restart/reload); GUI run of `src/Bloomfall.Game` | Run the project in the Godot editor or via the binary without `--headless` for ~30 s; capture `screencapture` screenshots at boot and ~20 s in (best-effort — if no display is available, record the reason; the headless equivalent TC-13 stands). Then `dotnet test tests/Bloomfall.Game.Tests --filter "FullyQualifiedName~Hud"` | Mechanical criteria: `HudLabels_Format_IncludesPhase` and `Hud_PhaseLabelUpdatesOnTransition` pass (HUD tuple is 4-wide incl. `Phase: <RunPhase>`; label walk Scouting → Combat → Tending → Combat with park pin 309). GUI run produces no `SCRIPT ERROR` in console output; both screenshot files exist (or the no-display reason is recorded). Exit code 0 on the test probe. | TC-14.boot.png, TC-14.late.png (best-effort), TC-14.log |

## Coverage map

| AC | Case(s) | Notes |
|----|---------|-------|
| AC 1 (Scouting → Combat via BeginWave) | TC-01 | Kickoff legality + Scouting freeze + wave-1 arming. |
| AC 2 (Combat → Tending at completion, reward once) | TC-02, TC-11 | Park + one-shot `LastRewardedWave` gate; wave-2 park pin 185. |
| AC 3 (Tending → Combat via Ready; Victory table-driven) | TC-03, TC-04, TC-11 | Ready seam legality; wave-4 terminal parks Tending (deviation 1), Victory is table-driven and out of M3-001 scope — no manual case forces Victory. |
| AC 4 (frozen non-Combat = zero tick advancement) | TC-05, TC-01 | Scouting/Tending/Victory frozen; trickle accumulator preserved. Defeat's early return is subsumed (covered by suite TC-12). |
| AC 5 (sap-only waves complete immediately) | TC-04 | Wave 5 SapLevel gate, +54 once. Compositions land in M3-002. |
| AC 6 (action matrix) | TC-07 | Full command × phase sweep incl. rejection detail messages. |
| AC 7 (combat-only cooldowns freeze) | TC-06, TC-05 | Gate pin + transition-seam freeze pins. |
| AC 8 (over-feed reset at Tending entry) | TC-08 | Latch trips >40; Combat feeding excluded; reset at entry (night-shift decision, story-plan Risk 5). |
| AC 9 (Scouting wave preview, read-only) | TC-09 | Wave 1/4 pins; sap-only empty vents; no mutation. |
| AC 10 (determinism) | TC-10 | Two-run JSON equality + RunState serializability. |
| AC 11 (boot kickoff rework + HUD phase; manual/GUI) | TC-13 (headless), TC-14 (GUI) | Boot auto-starts Combat from Scouting (story-plan Risk 4) — Scouting is visible only as the pre-kickoff frame; the player-driven scout gate is M6-002/M7-002. |
| Regression (blast radius: TickClock epsilon, WaveScript/EnemyMarch rework, ViewSync harnesses) | TC-11, TC-12 | Trickle pins, wave-chain pins, full suites. |

No AC is left uncovered. AC 3's Victory branch is only partially coverable in
this milestone: wave 4 is terminal-by-park and the 12-wave table/Victory flow
lands in M3-002 — the table-driven shape is pinned by
`PhaseStateMachine_Wave4CompletionVictoryIsTableDriven` instead.

## Out of scope

- **Interactive Scouting UI** (player-driven wave start button) — tutorial beat, M6-002/M7-002.
- **Victory screen / 12-wave table / pressure scaling / dream triggers** — M3-002.
- **Sap-only wave compositions** (waves 5–11 are placeholders) — M3-002.
- **RunState snapshot/restore (mercy checkpoint/replay)** — M3-003; TC-10 only verifies serializability.
- **Bench graft / dream choice commands** (Tending-only, no command yet) — M4-002/M3-005.
- **BACKLOG-005 harness features** (`--qa-script`, `--qa-screenshot`, `dump-state`) — not landed; cases use current tooling as stated.
- **Corruptor/rot rendering** — known view gap from M2-003 (no RotTile references; guarded sprite fallback); not a story defect.
- **Audio, performance, frame interpolation smoothness** — not mechanically checkable here.
- **GUI screenshot OCR** — phase-label correctness is proven by `HudLabelTests` (TC-14 probe); screenshots are best-effort visual evidence only.