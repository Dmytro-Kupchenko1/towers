---
story-key: M3-002-wave-director-twelve-waves
step: 6
subject: PROGRESS/stories/M3-002-wave-director-twelve-waves/story-plan.md + PROGRESS/stories/M3-002-wave-director-twelve-waves/impl-report.md
subject-revision: 741e79d + 69b7efb6 + 436d4896
produced-at: 2026-12-23 10:36
---

# Manual Test Plan: M3-002-wave-director-twelve-waves

## Environment contract

- **Branch / tree**: `sdlc/M3-002-wave-director-twelve-waves`, base HEAD `741e79d`.
  Step 5's changes are **uncommitted in the working tree** (step 7 owns commits) —
  QA runs against the working tree as-is. Do not commit, do not touch
  `PROGRESS/INDEX.md` or story frontmatter `state`.
- **Stale-assembly checklist (mandatory before every Godot run)**:
  1. `dotnet run --project tools/SyncData` (diff touches `data/waves/heartwood.json`
     and `data/enemies.json` — SyncData is required, not optional).
  2. `dotnet build BLOOMFALL.sln` — expect **0 warnings, 0 errors**.
  3. GUI runs: restart the Godot editor (or Build → Reload Current Project) after
     any build — a stale in-memory assembly is the #1 cause of false GUI verdicts.
- **Godot binary**: `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
- **No `timeout` on macOS** (BACKLOG-004 standing workaround): cap runs with
  `cmd & pid=$!; sleep N; kill $pid`; exit code 143 = our SIGTERM, not a crash.
- **Seeds**: the Godot boot run uses sim seed **1234** (`Boot.cs`); xunit probes
  use their fixed harness seeds. M3-002 spawns are data-driven (no RNG draws in
  the wave schedule), so determinism is by construction; the seed is still
  recorded per case as evidence.
- **Harness availability**: BACKLOG-005 QA harness (`--qa-script`,
  `--qa-screenshot`, state dump) has **not landed** — `grep -rn "qa-script" src/ tools/`
  is empty. Scripted `RunState` assertions therefore run as `dotnet test --filter`
  probes against the shipped xunit facts (all pins below are already encoded in
  tests from step 5). If a probe needs a state dump QA may add a temporary probe
  fact (step-5 precedent) and delete it after capturing evidence.
- **Automated baseline (impl-report)**: Sim tests **226/226**, Game tests **34/34**,
  Tool tests **57/57** green. QA re-runs must match these counts exactly; any drift
  is a fail to investigate, not a pass.
- **Evidence convention**: `PROGRESS/shared/M3-002-wave-director-twelve-waves/evidence/TC-NN.<suffix>`.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC1 | headless | seed: harness-fixed; clean build | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveDataTests.Run_LoadsWaves2To4_FromData\|FullyQualifiedName~WaveDataTests.Run_LoadsWaves5To12_FromData"` | `Passed!  - Failed:     0, Passed:     2` — waves 1–4 keep pinned M0-002/M2-003 shape; waves 5–12 load with per-wave enemy-id→count maps (W5 10 ash_moth+4 cinderling … W12 1 soloist+2×8 cinderling) | `TC-01.log` |
| TC-02 | AC2 | headless | seed: harness-fixed | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveDataTests.RewardCurve_ExactAppendixB\|FullyQualifiedName~EconomyTests.GrantWaveReward_Wave1_Adds30_FromData\|FullyQualifiedName~EconomyTests.GrantWaveReward_UnknownWave_NoGrant"` | `Passed:     3` — exact curve 30/35/40/45/50/55/60/65/70/80/90 for waves 1–11 (W8=65 not 72, W10=80 not 84), **no** wave-12 `sap_reward`; wave-1 grant adds 30; unknown wave (12) no-ops | `TC-02.log` |
| TC-03 | AC3 | headless | seed: harness-fixed | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveDataTests.PressureFlags_Waves4810\|FullyQualifiedName~PhaseStateMachineTests.PhaseStateMachine_ReadyPreview_Wave1AndWave4"` | `Passed:     2` — flagged set == {4, 8, 10} exactly (wave 11 unflagged per CONSISTENCY_AUDIT M1); `Sim.PreviewNextWave` reports pressure for wave 4 | `TC-03.log` |
| TC-04 | AC4 | headless | seed: harness-fixed | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveDataTests.DreamTriggers_Waves2610\|FullyQualifiedName~WaveDirectorTests.DreamEvents_OnlyAfterWaves2610"` | `Passed:     2` — data flags on waves {2, 6, 10}; driving those waves to completion emits exactly one `DreamEvent(AfterWave = n)` each into `Sim.DreamEvents`; no other wave emits; no modal/RunModifiers (M3-005 scope) | `TC-04.log` |
| TC-05 | AC1, AC10 | headless | seed: harness-fixed | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveDataTests.VentsByWave_CoversWaves1To12\|FullyQualifiedName~WaveDataTests.ReferentialIntegrity_WaveTable"` | `Passed:     2` — `vents_by_wave` complete for waves 1–12; every wave enemy id resolves in `data/enemies.json`, every vent id exists in `data/maps/heartwood.json`; unknown vent id → `vent_id_unknown` fail-fast | `TC-05.log` |
| TC-06 | AC7 | headless | seed: harness-fixed | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~EnemyStatsDataTests"` | `Passed:     3` — ash_moth {hp 25, leak 3, speed 3.5, flying}, burrower {40, 4, 2.0, burrower}, spore_thief {30, 2, 4.0, ground}, soloist {300, 25, 1.0, ground} (exact §10 hp/leak); every wave-table enemy id has stats after Run wiring (no silent spawn drops in waves 5–12) | `TC-06.log` |
| TC-07 | AC5 (sap-only gate rework, waves 5–11) | headless | seed: harness-fixed | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PhaseStateMachineTests.PhaseStateMachine_ScriptedWave5CompletesOnSpawnExhaustion_LockedUntilTendingReady"` | `Passed:     1` — Heartwood waves 5–11 are **scripted**, not SapLevel-gated: wave 5 completes via spawn exhaustion + leak clearance at pinned tick **2677**, reward 50 granted once, SapLevel 62 (= 100 − 38 leak); wave locked in Tending until Ready; the sap-only gate branch remains inert-but-shaped for future maps | `TC-07.log` |
| TC-08 | AC5 regression (old wave-4 terminal retired) | headless | seed: harness-fixed | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveScriptTests.Wave4PressureE2E\|FullyQualifiedName~PhaseStateMachineTests.PhaseStateMachine_Wave1CompletionParksTending_ReadyArmsWave2"` | `Passed:     2` — wave 4 is no longer terminal: planted E2E transitions (289,2),(717,3),(1307,4),(2047,5),(2656,6) — wave 4 completes → Tending → wave 5 arms; SapLevel 20, wallet 240, wave 6, LastRewardedWave 5, Enemies empty at window end 2656; wave-1 completion parks Tending and Ready arms wave 2 (M3-001 seam intact) | `TC-08.log` |
| TC-09 | AC6 | headless | seed: harness-fixed | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveScriptTests.WaveScript_Wave12Terminal_Victory\|FullyQualifiedName~WaveDirectorTests.Wave12Completion_Victory\|FullyQualifiedName~PhaseStateMachineTests.PhaseStateMachine_Wave12CompletionVictoryIsTableDriven"` | `Passed:     3` — wave-12 completion (queues exhausted + enemies cleared, terminal tick **8522**) sets `Phase == Victory` directly: no Tending park, no wave 13 (`HasWave(13)` false); `LastRewardedWave = 12`; GrantWaveReward no-ops (no wave-12 reward); leak-only terminal SapLevel 43, wallet 740; `Ready` in Victory rejects | `TC-09.log` |
| TC-10 | AC8 | headless | seed: harness-fixed; trickle disabled in-test | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~SoftLockGuardTests"` | `Passed:     4` — with wallet 0 + no planted organisms + Combat + wave in WaveSapRewards: +5 sap burst every 600 ticks (EVERY multiple, not just first); cumulative drip stops at the wave's `sap_reward` cap; inert when organisms exist / wallet > 0 / wave 12 (no reward) / non-Combat; params `{sap_per_burst: 5, period_ticks: 600, cap: "wave_sap_reward"}` load from `data/waves/heartwood.json` (no C# constants); counter resets in `Ready()` | `TC-10.log` |
| TC-11 | AC9 | headless | seed: harness-fixed | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~SeasonScheduleTests"` | `Passed:     2` — Heartwood `"seasons": "fixed"` resolves to Eternal Summer, no season turn fires at wave 4/8 completion; unknown season falls back to first entry (structure for other maps inert here) | `TC-11.log` |
| TC-12 | AC5 (M3-001 phase-machine integration) | headless | seed: harness-fixed | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~PhaseStateMachineTests.PhaseStateMachine_ScoutingBeginWaveEntersCombat_TendingFrozen\|FullyQualifiedName~PhaseStateMachineTests.ReadySeam_ScoutingRejected_TendingAccepted_CombatRejected\|FullyQualifiedName~PhaseStateMachineTests.PhaseStateMachine_CommandMatrix_AcrossPhases\|FullyQualifiedName~WaveDirectorTests.All12Waves_ParkReadyProgression"` | `Passed:     4` — Scouting → Combat via `Sim.BeginWave()`; completion parks Tending; `ReadyCommand`/`Ready()` arms Wave+1 in Tending only (Scouting/Combat/Victory/Defeat reject PhaseIllegal); the full 12-wave park→Ready progression holds through the M3-001 seams | `TC-12.log` |
| TC-13 | AC5 (determinism) | headless | fixed seeds (harness) | `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~DeterminismTests\|FullyQualifiedName~WaveDirectorTests.TwoRuns_IdenticalSpawnLogs1To12\|FullyQualifiedName~WaveOneLoopTests.SameSeed_DoubleRun_IdenticalState\|FullyQualifiedName~EconomyTests.SameSeed_IdenticalEconomyState"` | `Passed:     5` — two same-seed Runs produce identical tick-by-tick spawn logs (enemy id, vent, release tick) across waves 1–12; tick-4000 pins: wave 7, LastRewardedWave 6, WaveActiveSinceTick 3226, Phase Combat, SapLevel 62, wallet 375, 1 enemy on field | `TC-13.log` |
| TC-14 | All (full-suite regression) | headless | SyncData → build first | `dotnet build BLOOMFALL.sln && dotnet test tests/Bloomfall.Sim.Tests && dotnet test tests/Bloomfall.Game.Tests && dotnet test tests/Bloomfall.Tool.Tests` | Build: 0 warnings, 0 errors. Sim **226/226**, Game **34/34**, Tool **57/57** — counts must match the impl-report baseline exactly (drift = fail). Covers blast radius: `Sim.cs`, `Run.cs`, `WaveDirector.cs`, `WaveScript.cs`, both data files, retargeted Determinism/Economy/PhaseStateMachine/WaveData/WaveScript suites | `TC-14.log` |
| TC-15 | AC5/AC6 (headless smoke, data-diff gate) | headless | seed **1234**; SyncData → build done; working tree as-is | `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . & pid=$!; sleep 15; kill $pid` (no `timeout` on macOS; exit 143 expected). Capture stdout to `TC-15.log`. | Log contains `Bloomfall boot — run seeded, phase=Combat`; `Bloomfall sim tick — tick=` lines at least tick=60…300 (sim parks Tending ≈ tick 309 after wave-1 completion — freeze there is expected, not a hang); zero `SCRIPT ERROR`, zero `NullInstance`, zero unhandled exceptions; exit 143 (our SIGTERM) | `TC-15.log` |
| TC-16 | AC1/AC5/AC7 (GUI visual + stale-assembly gate) | gui | seed **1234**; full stale-assembly checklist: SyncData → `dotnet build BLOOMFALL.sln` → **restart/reload the Godot editor** → run | Run GUI: `/Applications/Godot_mono.app/Contents/MacOS/Godot --path src/Bloomfall.Game` (from a freshly reloaded editor). Observe boot + first wave. Best-effort screenshot of the Heartwood grid during wave 1 (`TC-16.png`); if no display is available, record the reason in the report — the headless equivalent (TC-15) must still pass. | Boot log line `Bloomfall boot — run seeded, phase=Combat`; `Bloomfall sim tick` lines advance; wave-1 enemies (cinderlings, vents N/E) visibly march on the Heartwood grid; sim parks at Tending ≈ tick 309 (no Ready input is wired in Boot yet — the park is expected, not a defect); no SCRIPT ERROR. Screenshot shows the grid + marching enemies (wave-5+ roster visuals are NOT expected in a short run — waves 5–12 need Ready input not present in Boot) | `TC-16.png` + `TC-16.log` |

### Execution notes

- TC-01…TC-13 are `dotnet test --filter` probes; run them from a fresh build
  (`dotnet build BLOOMFALL.sln` first) so the probe binaries reflect the working
  tree. Each probe's pass criterion is the xunit summary line plus the pins above
  (the pins are encoded in the shipped tests from step 5 — see worklog "Key
  empirical pins").
- If any probe fails, do not retune pins to make it pass: capture the failure
  output as evidence and file a bug report (`PROGRESS/shared/<story-key>/bugs/`).
- TC-14's count equality (226/34/57) is the regression gate for the churned
  suites (Economy/PhaseStateMachine/Determinism retargets, cycles 3–4 and 9).
- TC-15/TC-16 together satisfy the Godot smoke gate that the `data/` diff
  requires (impl-report Verification row); TC-16 additionally exercises the
  stale-assembly checklist end-to-end.

## Coverage map

| AC | Summary | Cases |
|----|---------|-------|
| AC1 | 12-wave table populated per Appendix B + vents_by_wave 1–12 | TC-01, TC-05, TC-16 |
| AC2 | Exact reward curve 30→90, wave 12 none | TC-02 |
| AC3 | Pressure flags {4, 8, 10} + preview reports them | TC-03 |
| AC4 | Dream triggers after waves 2/6/10 — event emission only | TC-04 |
| AC5 | Real deterministic 12-wave director through M3-001 phase machine | TC-07, TC-08, TC-12, TC-13, TC-15, TC-16 |
| AC6 | Wave 12 ends run in Victory (no Tending park, no wave 13) | TC-09, TC-15 (boot→wave-1 loop only; full 12-wave live playthrough needs Ready input not wired in Boot — covered by TC-09/TC-13 scripted pins) |
| AC7 | Enemy stats for ash_moth/burrower/spore_thief/soloist (§10 exact) | TC-06 |
| AC8 | Soft-lock guard +5 Sap/10s capped at wave sap_reward | TC-10 |
| AC9 | Season schedule: Heartwood Eternal Summer fixed | TC-11 |
| AC10 | Load + referential validation (fail-fast loader contract) | TC-05, TC-14 |

Sap-only waves 5–11 (task item): Heartwood no longer has sap-only waves — waves
5–11 are scripted and complete on spawn exhaustion; the SapLevel gate branch is
kept inert for future maps. Covered by TC-07 (wave-5 scripted completion pin
2677) and TC-08 (wave-4 → wave-5 transition proving the old wave-4 terminal is
gone). Wave-12 no-reward no-op: TC-02 + TC-09.

No AC is left uncovered. Harness gap: BACKLOG-005 (`--qa-script`/`--qa-screenshot`/
state dump) is not landed, so scripted RunState assertions ride on shipped xunit
probes; a live 12-wave GUI playthrough (clicking Ready between waves) is not
executable with current tooling because Boot has no Ready input — when BACKLOG-005
lands, add a scripted 12-wave run case there.

## Out of scope

- Dream content, two-option modals, `RunModifiers` application (M3-005).
- Soloist boss mechanics: organ-copy at 100/60/20% HP, HP-threshold escort
  re-wiring, branch-ignoring walk, corpse-pile payout, Seeds ×3 win payout (M6-001).
- Enemy behaviors and drops: burrower tunneling, spore-thief organ steal,
  ash-moth air targeting (M3-004).
- RunState snapshot/restore + wave-11 mercy checkpoint (M3-003/M6).
- Season turns/modifiers for other maps; The Crown's schedule loop.
- Tending-phase timer (Appendix B "30s tending" stays player-paced Ready per M3-001).
- Audio, performance, HUD layout polish.
- Leacher drain interaction with the guard (M5 territory).