---
story-key: M3-002-wave-director-twelve-waves
step: 4
subject: PROGRESS/stories/M3-002-wave-director-twelve-waves/impl-plan.md
subject-revision: f23e258 + 8207bad6
evaluated-at: 2026-12-23 04:12
---

# Implementation Plan Evaluation: M3-002-wave-director-twelve-waves

## Verdict: APPROVED

Verified against the repo at f23e258: data/waves/heartwood.json (11 waves,
waves 1–4 pinned shape + rewards 30/35/40/45, waves 5–11 sap-only linear
54/60/66/72/78/84/90, wave 12 absent), data/enemies.json (four stat-less rows
confirmed), data/maps/heartwood.json (vents vent_north/vent_east,
`"seasons": "fixed"`, sap 100), Run.cs script loop + enemy-stat skip +
sap_reward default, Sim.cs Ready/ReadyCommand/Step-5b/GrantWaveReward seams,
WaveDirector stub, and all six referenced test files with their pins.

## Checklist results

1. **Coverage — PASS.** Every AC 1–10 from story-plan.md maps to ≥1 test via
   the plan's AC→test map: C1→AC 7, C2→AC 1/2/3, C3→AC 10, C4→AC 5, C5→AC 4,
   C6→AC 6, C7→AC 8, C8→AC 9, C9→final regression; each AC has a dedicated
   test (AC 9 gets SeasonScheduleTests, AC 10 its own referential-integrity
   cycle).
2. **TDD ordering — PASS.** Every cycle states the failing test (Red) before
   the implementation (Green) with an explicit Verify command; cycles 1–3 are
   data-only so the suite stays green between cycles, and each Sim.cs edit is
   one AC (ordering rationale section).
3. **Realism — PASS.** All referenced files exist: `src/Bloomfall.Sim/Waves/`
   (WaveDirector.cs stub, WaveScript.cs, WavePreview.cs, SpawnQueue.cs),
   `tests/Bloomfall.Sim.Tests/` (WaveDataTests, WaveScriptTests,
   PhaseStateMachineTests, DeterminismTests, EnemyStatsDataTests,
   RunDataRootTests), `data/enemies.json` (four stat-less rows),
   `data/waves/heartwood.json` (linear placeholder confirmed). New files
   (DreamEvent.cs, SeasonSchedule.cs, SoftLockGuard, WaveDirectorTests,
   SoftLockGuardTests, SeasonScheduleTests) are clearly marked new. Commands
   are exactly `dotnet build BLOOMFALL.sln` / `dotnet test tests/Bloomfall.Sim.Tests`
   with correct filters, plus SyncData, the stale-assembly checklist, and the
   BACKLOG-004 no-`timeout` headless smoke. Non-blocking note: the plan cites
   bare `Sim.cs` — the real path is `src/Bloomfall.Sim/Core/Sim.cs` (Ready
   168–173, GrantWaveReward 142–146, Step-5b scripted-park block ~771+);
   the implementer should locate by symbol, not line number.
4. **Boundaries — PASS.** All numbers live in `data/` JSON: compositions,
   reward curve 30→90 with wave 8 = 65 / wave 10 = 80 (the fix over the
   current linear 54/60/66/72/78/84/90) and wave 12 with no `sap_reward`,
   pressure {4,8,10}, dreams {2,6,10}, guard params 5/600/wave-cap, and the
   exact §10 enemy hp/leak (ash_moth 25/3, burrower 40/4, spore_thief 30/2,
   soloist 300/25) with invented speeds flagged as tuning; no Godot refs in
   new Sim files; WaveDirector/SoftLockGuard/SeasonSchedule are wired from
   Run.cs; WavePreview shape unchanged.
5. **Determinism — PASS.** No RNG draws added (WaveDirector takes the run
   `Rng` as the §3.14 seam only, unused in M3-002); the dual-run spawn-log
   equality test pins the schedule; `RunState` gains no fields (dream events
   and the guard cumulative counter are transient Sim-level, deferred to
   M3-003); the guard uses integer tick arithmetic only.
6. **Size — PASS.** One coherent PR on `sdlc/M3-002-wave-director-twelve-waves`:
   9 contained red-green cycles, with the test churn (WaveScriptTests
   terminal retarget, PhaseStateMachineTests wave-12 rewrite, DeterminismTests
   park pins 309/738/1328/2068 + wave-5-armed tail) explicitly scheduled in
   cycles 2/4/6.

Cross-checks against the approved step-2 evaluation and GDD/ARCHITECTURE:
Appendix B waves 5–12 compositions and rewards match the plan's Cycle 2 table
exactly (W5 10 ash_moth+4 cinderling +50 … W11 +90, W12 boss + 2×8 cinderling
escorts, win = Seeds ×3); dreams table triggers {2,6,10}; ARCHITECTURE §3.10
pressure {4,8,10} and Heartwood fixed Eternal Summer; CONSISTENCY_AUDIT M1
(wave 11 unflagged) and M10 (guard wording); `RunPhase.Victory` exists
(RunPhase.cs line 12) and `ReadyCommand` rejects non-Tending phases (M3-001
gate), so the Cycle 6 Victory branch and PhaseIllegal regression pin are
sound; `GrantWaveReward` is a safe no-op for wave 12 (absent from
`WaveSapRewards`, Sim.cs 142–146).

Non-blocking implementer note (Cycle 6 / Cycle 4 arithmetic): the plan's
"soloist leak 25 vs SapLevel 100 means a leak-only run survives wave 12"
holds only if SapLevel is still 100 at wave 12 — i.e. waves 1–11 enemies must
be killed via inline `EnemyStats` + lethal organisms (story-plan Risk 4),
because pure leak drain is 38 (W5) + 60 (W6) + 44 (W7) + 42 (W8) + 72 (W9)
+ 62 (W10) + 97 (W11) = 415, and a leak-only waves 1–4 already drains
SapLevel to ~7 (existing pin). If waves 1–4 run leak-only (SapLevel ≈ 7) and
waves 5–11 are killed, the wave-12 soloist leak (25) drives SapLevel ≤ 0 →
defeat before Victory; the implementer must kill wave-12 enemies too (or pin
the reset explicitly). Cycle 6's own "assert SapLevel > 0 at completion" pin
forces this discovery, and Cycle 4's "SapLevel below the old sap-gate
threshold" assert works under the leak-only-waves-1–4 + killed-waves-5–11
reading (7 < 54). No plan change required.