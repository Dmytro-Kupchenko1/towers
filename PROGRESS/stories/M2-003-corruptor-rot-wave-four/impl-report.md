---
story-key: M2-003-corruptor-rot-wave-four
step: 5
subject: impl-plan.md + impl-plan-evaluation.md
subject-revision: 08a22ea + 13429e6c + a4747bca
produced-at: 2026-12-22 17:25
---

# Implementation Report: M2-003-corruptor-rot-wave-four

## Branch

`sdlc/M2-003-corruptor-rot-wave-four` (from `08a22ea`, main). All changes left
uncommitted in the working tree per step-5 contract (step 7 commits).

## Cycles executed

| # | Test | Red confirmed | Green confirmed |
|---|------|---------------|-----------------|
| 1 | `EnemyStatsDataTests` (soil_poison parse + husk/corruptor stats) | yes — filter matched no test / stat fields absent | yes |
| 2 | `HarvestSourceTests` (RotTile.Source, harvest payout by source) | yes — Source field absent | yes |
| 3 | `CorruptorPoisonTests` (walk-poison lays corruptor-source rot on tile crossing) | yes — no poison hook | yes |
| 4 | `RotBloomTests` (5 tests: threshold load, one-shot bloom, pile→rot, no payout, latch) | yes — no bloom system | yes |
| 5 | `WaveDataTests.Run_LoadsWaves2To4_FromData` | yes — waves 2–4 absent from data/loader | yes |
| 6 | `WaveScriptTests` (4 tests) + `WaveOneLoopTests` + Economy pin updates ×6 + `HudLabelTests` | yes — 15 failures observed (Wave defaulted 0; spawn block gated on TryGetActive(0)) | yes — Sim 195/195, Game 37/37 |
| 7 | `WaveScriptTests.Wave4PressureE2E` | yes — plan's literal leak-only pins (309/738/1328/2068, husk-less SapLevel formula) failed against the planted run | yes — empirical pins green; Sim 196/196 |
| 8 | `DeterminismTests.Determinism_TwoRunsWaves1To4_IdenticalState` | yes — filter matched no test (new file) | yes — green immediately (no ordering nondeterminism surfaced; plan expected none); Sim 197/197 |
| 9 | Retire WaveRewardGate (no new xunit test per plan; Boot is Node2D) | yes — deleting the gate broke Boot.cs compile (CS0246 ×3) | yes — build 0 errors, Game 32/32, Sim 197/197 |
| 10 | Manual gate: SyncData → build → headless smoke → GUI run | n/a (gate) | yes — see Full verification |

Cycle 7 detail: the probe run (temporary `ProbeWave4.cs`, deleted after use)
pinned the planted waves 1–4 timeline empirically: planted completions land
**earlier** than leak-only (289/717/1307/2047 vs 309/738/1328/2068) because the
two Bulb+Thorn plants kill most marchers before they leak. Leak counts:
12 cinderlings / 3 husks / 2 corruptors → SapLevel = 100 − 24 − 18 − 6 = **52**
(the plan's formula omitted husks; husks leak 6 each, GDD §10). Wallet with
trickle zeroed: 120 − 80 planting + 150 rewards = **190**, +45 granted exactly
once at the wave-4 terminal tick 2047. Wave-4 spawns: 8 cinderlings
(dues 0–210) + 3 corruptors (dues 240/270/300), all vent_east [23,8], released
at ticks 1308–1517 + 1547/1577/1607 (activation 1307). Fertility stayed 0.2
(no piles → no decay within the run), bloom never fired.

Cycle 9 detail: `WaveRewardGate.cs` + `WaveRewardGateTests.cs` deleted (5 tests
retired with it). `Boot._Process` now watches `State.Wave` changes and emits the
advance log/hint beat; the sim's WaveScript completion owns reward → advance.
Stale "0 until M3-002" comments updated in `Hud.cs` and `HudLabelTests.cs`.

## Files changed

**Sim (src/Bloomfall.Sim):**
- `Core/RunState.cs` — `FirstRotBloomFired` latch, `WaveActiveSinceTick`, `LastRewardedWave`
- `Core/Sim.cs` — corruptor walk-poison hook on tile crossing; bloom pass call; spawn block (WaveScript queues, `ReleaseDue(Tick − WaveActiveSinceTick)` per queue at queue's VentTile); completion/advance check (5b) after leak resolution
- `Economy/CorpseDecaySystem.cs` — one-shot fertility-driven rot bloom pass (all piles → rot tiles, source "corpse", bypass 45s/90s timers, no payout)
- `Economy/EconomyConfig.cs` — `rot_bloom_threshold` load
- `Entities/Enemy.cs` — `EnemyStats.SoilPoison`
- `Entities/RotTile.cs` — `Source` ("corpse" default / "corruptor")
- `Run.cs` — wave 1 activation (`State.Wave = 1`), script-shaped wave parse (`vent_groups` queues vs legacy single `vent`), enemy stats + economy wiring incl. `RotBloomThreshold`
- `Waves/SpawnQueue.cs` — `IsExhausted`
- `Waves/WaveScript.cs` (new) — `WaveDefinition` + `WaveScript` (HasWave/TryGetActive)

**Game (src/Bloomfall.Game):**
- `Scenes/Boot.cs` — WaveRewardGate retired; wave-change watcher in `_Process`
- `Ui/Hud.cs` — stale comment updated
- `WaveRewardGate.cs` (deleted)

**Data:**
- `data/enemies.json` — husk {hp 90, leak 6, speed 1.5, ground}, corruptor {hp 50, leak 3, speed 1.5, ground, soil_poison true}
- `data/fertility.json` — `rot_bloom_threshold: 0.6`
- `data/waves/heartwood.json` — waves 2–4 with `vent_groups` (N/E split, dues start_due + i×30), rewards 30/35/40/45, `vents_by_wave` 1–4, waves 5–11 sap-only
- `src/Bloomfall.Game/res/data/*` — SyncData mirror of the above (tracked; updated by Cycle 10 SyncData)

**Tests:**
- New: `EnemyStatsDataTests.cs`, `HarvestSourceTests.cs`, `CorruptorPoisonTests.cs`, `RotBloomTests.cs` (5), `WaveDataTests.cs`, `WaveScriptTests.cs` (5 incl. `Wave4PressureE2E`), `DeterminismTests.cs`
- Updated: `CombatTests.cs`, `CorpseDecayTests.cs`, `CorpsePileTests.cs`, `EconomyTests.cs` (6 pins), `EnemyMarchTests.cs`, `ToolBeltTests.cs`, `WaveOneLoopTests.cs`, `HudLabelTests.cs`
- Deleted: `WaveRewardGateTests.cs` (5)

## Data changes

`data/enemies.json`, `data/fertility.json`, `data/waves/heartwood.json` (see
above). All game numbers live in data/ per ARCHITECTURE §1; no C# constants for
leak damage, speeds, bloom threshold, or wave composition.

## Full verification

- `dotnet build BLOOMFALL.sln` — **0 errors** (5 pre-existing xUnit2013 warnings in test projects, benign: RotBloomTests.cs:133, ToolBeltTests.cs:571).
- `dotnet test tests/Bloomfall.Sim.Tests` — **197/197 passed**.
- `dotnet test tests/Bloomfall.Game.Tests` — **32/32 passed** (37 − 5 retired gate tests).
- `dotnet test tests/Bloomfall.Tool.Tests` — **57/57 passed**.
- Cycle 10 manual gate:
  - `dotnet run --project tools/SyncData` → synced.
  - Headless smoke (`Godot --headless .`, 15 s kill): boot logged `phase=Combat` with res/data; **14** `Bloomfall sim tick` lines; **0** occurrences of SCRIPT ERROR / Invalid set index / null instance / Cannot instantiate C# script; wave-advance beats fired ("wave 1 cleared, wave 2 active", "wave 2 cleared, wave 3 active") — waves progress past 1 as the script advances.
  - GUI run with the stale-assembly checklist (SyncData → build → fresh assembly → run): 0 error canaries, sim ticks + wave 1→2 advance logged. (Visual HUD/rot-trail/bloom observation is step 6b QA territory; bloom crossing wave is an empirical QA observation per Risk 2.)

## Deviations from plan

1. **Cycle 7 SapLevel formula**: the plan's `SapLevel = 100 − 2×leakedCinderlings − 3×leakedCorruptors` omits husks. Empirically 3 husks leak (wave 3, speed 1.5, 90 HP — thorns can't kill them in range), each dealing 6 → SapLevel = **52**, not 70. Pinned empirically with per-type leak attribution in the test.
2. **Cycle 7 completion ticks**: planting shifts completions earlier (289/717/1307/2047 vs the plan's leak-only 309/738/1328/2068). The test pins the planted timeline; the leak-only timeline remains pinned separately by `WaveScriptTests`' other tests.
3. **Cycle 10 GUI run**: executed headless + brief GUI boot with the full checklist; no human is present to observe the HUD visually (night-shift mode), so visual confirmation defers to step 6b manual QA.

## Open issues

- None blocking. The empirical bloom-crossing wave (whether fertility ever crosses 0.6 in a natural run — piles only form when organisms kill enemies, and fertility gain sources are Maw/decay) is a QA observation item (Risk 2), not a sim defect: the bloom system is pinned green by `RotBloomTests` with scripted fertility.