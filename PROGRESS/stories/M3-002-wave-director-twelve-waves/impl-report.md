# Impl Report — M3-002-wave-director-twelve-waves (step 5, TDD)

- subject-revision: 741e79d + 8207bad6
- produced-at: 2026-12-23
- branch: `sdlc/M3-002-wave-director-twelve-waves` (base HEAD 741e79d)
- worklog: `PROGRESS/stories/M3-002-wave-director-twelve-waves/worklog.md`

## What was built

Real 12-wave Heartwood wave table and director, replacing the 4-wave stub:

1. **data/waves/heartwood.json rewritten** — waves 1–12 scripted with spawn
   schedules (interval 30, dues = start_due + i×30), sap rewards
   30/35/40/45/50/55/60/65/70/80/90 (wave 12: none), pressure waves {4,8,10},
   dream waves {2,6,10}, `soft_lock_guard` block
   `{sap_per_burst: 5, period_ticks: 600, cap: "wave_sap_reward"}`.
2. **WaveDirector real** (`src/Bloomfall.Sim/Waves/WaveDirector.cs`) — holds
   WaveScript + seeded Rng (`director` stream) + optional Sim ref; release rule:
   a wave armed at tick T releases due-0 at T+1 and due d≥30 at T+d. Wired from
   `Run.cs` as `sim.Director`. Park suppression sets `LastRewardedWave = wave`.
3. **Completion rewrite** (`Sim.cs` step 5b) — scripted waves complete on spawn
   exhaustion + leak clearance; dream-wave arm emits a `DreamEvent` once into
   transient `Sim.DreamEvents`; terminal check is table-driven
   `HasWave(wave + 1)` → wave 12 lands `Phase = Victory` directly (marks
   `LastRewardedWave = 12`; GrantWaveReward no-ops since wave 12 has no reward).
4. **Sap-only gate rework** — Heartwood has no sap-only waves anymore; the gate
   branch remains for future maps. Wave 5+ drains are real (38–97 leak damage
   per wave), Defeat fires when `SapLevel ≤ 0`.
5. **Soft-lock guard** (`src/Bloomfall.Sim/Waves/SoftLockGuard.cs`, step 7b) —
   fires when wallet == 0 && no planted organisms (`State.Organisms`) && wave in
   WaveSapRewards && cumulative drip < cap && `sinceArm > 0 && sinceArm % 600 ==
   0`; bursts 5 sap at EVERY multiple of 600; counter transient, reset in
   `Ready()`. Run.cs fail-fast loads `soft_lock_guard`.
6. **Season schedule** (`src/Bloomfall.Sim/Waves/SeasonSchedule.cs`) — `Sim.Seasons`
   map loaded from data; unknown season falls back to first entry.
7. **RunState untouched** — all new state (DreamEvents, guard counter, Director)
   is transient; serializability preserved (AC 10).

## Tests (TDD, 9 cycles — see worklog)

New/rewritten test files:
- `WaveDataTests.cs` — 12-wave table validation (9 facts).
- `WaveDirectorTests.cs` — new, 4 facts (release timing, dream emission, queue
  exhaustion, park suppression).
- `SoftLockGuardTests.cs` — new, 4 facts (burst conditions, every-600 cadence,
  cap, reset on Ready).
- `SeasonScheduleTests.cs` — new, 2 facts.
- `WaveScriptTests.cs` — new, 5 facts: full 176-spawn timeline waves 1–12
  (completions 309/738/1328/2068/2677/3226/4026/4766/5716/6393/7553/8522-Victory),
  rewards once each, terminal Victory (SapLevel 43), Wave4PressureE2E planted
  run (transitions (289,2),(717,3),(1307,4),(2047,5),(2656,6); SapLevel 20;
  wallet 240; wave 6; LastRewardedWave 5).
- `DeterminismTests.cs` — retargeted: heal at wave-≥5 arms; tick-4000 pins
  (wave 7, SapLevel 62, wallet 375, 1 enemy, rot tiles).
- `EconomyTests.cs` — harness heals at wave-≥5 arms; pins re-derived:
  3600 → wallet 382 / SapLevel 90; 5400 → wallet 511.
- `PhaseStateMachineTests.cs` — wave-12 terminal Victory at 8522, truncated-table
  terminal lands Victory, scripted wave-5 completion pin 2677, Ready-preview
  scripted chain waves 5–11.

## Verification

- `dotnet build BLOOMFALL.sln` — **0 warnings, 0 errors**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **226/226 passed**.
- `dotnet test tests/Bloomfall.Game.Tests` — **34/34 passed**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **57/57 passed**.
- Godot smoke gate (diff touches data/): SyncData → build → headless run
  (`--headless .`, killed after ~6 s). Log contains `Bloomfall sim tick`
  (ticks 60–300), zero SCRIPT ERROR / null instance; exit 143 = our SIGTERM,
  no crash.

## Deviations / notes for review

- **Wave-9 spawn pins**: first group fixed to 4767/4796/4826/…/5096 per the
  release rule (due 0 at anchor+1).
- **Wave4PressureE2E uses no SapLevel heal** deliberately: the wave-5 park at
  2656 coincides with the last escort leak; a heal would flip the
  leak-attribution sapDelta negative. Unhealed drain (48 + 32 = 80) never
  defeats (SapLevel 20 > 0).
- **Wave-12 completion marks LastRewardedWave = 12** unconditionally (5b branch);
  GrantWaveReward is a no-op for wave 12 (absent from WaveSapRewards).
- **data/enemies.json** gained ash_moth/spore_thief/soloist entries (leak
  damage 3/2/25) as part of the 12-wave roster.
- `PROGRESS/INDEX.md`, story frontmatter `state`, and `notices/workflow_issues.md`
  left untouched (orchestrator-owned).

No commits made — step 7 owns commit/PR.