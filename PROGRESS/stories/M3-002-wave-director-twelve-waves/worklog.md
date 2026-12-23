# Worklog — M3-002-wave-director-twelve-waves (step 5, TDD)

Branch: `sdlc/M3-002-wave-director-twelve-waves` (base HEAD 741e79d). No commits —
step 7 owns them. Story frontmatter untouched; INDEX.md untouched.

## Cycle 1 — data table (red → green)

- Red: extended `tests/Bloomfall.Sim.Tests/WaveDataTests.cs` to validate the
  12-wave Heartwood table (waves 1–12 present, spawn queues non-empty, sap
  rewards 30–90 with wave 12 none, pressure flags {4,8,10}, dream flags
  {2,6,10}, `soft_lock_guard` block {sap_per_burst 5, period_ticks 600,
  cap `wave_sap_reward`}).
- Green: rewrote `data/waves/heartwood.json` — waves 1–4 kept, waves 5–12
  scripted per the impl-plan spawn spec (interval 30, dues = start_due + i×30;
  vent assignments: cinderling/husk → N or E per plan, ash_moth → N,
  spore_thief → N, corruptor → N/E, soloist → vent_north [12,0] wave 12),
  rewards 30/35/40/45/50/55/60/65/70/80/90 (wave 12: none), pressure
  {4,8,10}, dream {2,6,10}, `soft_lock_guard` block. WaveDataTests 9/9 green.

## Cycle 2 — WaveDirector real (red → green)

- Red: new `tests/Bloomfall.Sim.Tests/WaveDirectorTests.cs` (4 facts):
  scripted-wave spawn release timing (due 0 at anchor+1, due d≥30 at anchor+d),
  dream-event emission on dream-wave arm, queue exhaustion tracking,
  park suppression via `LastRewardedWave = wave`.
- Green: rewrote `src/Bloomfall.Sim/Waves/WaveDirector.cs` — holds WaveScript +
  seeded Rng (`director` stream) + optional Sim ref; release rule pinned by the
  tests; `Sim.Director` property wired from `Run.cs`. New
  `src/Bloomfall.Sim/Waves/DreamEvent.cs` (record) + transient `Sim.DreamEvents`
  list. `WaveScript.cs`: `WaveDefinition` gains `bool Dream`. 4/4 green.

## Cycle 3 — completion rewrite + wave-12 Victory (red → green)

- Red: retargeted `PhaseStateMachineTests` — wave-4 terminal fact →
  wave-12 terminal (drive all 12 waves leak-only with SapLevel healing at every
  wave-≥5 arm; terminal 8522, Victory, LastRewardedWave 12, SapLevel 43 =
  100 − 57 soloist/cinderling leaks); truncated-table terminal now lands
  Victory, not the old Tending park.
- Green: `Sim.cs` step 5b rewritten — scripted waves complete on spawn
  exhaustion + leak clearance; the scripted branch emits DreamEvent once per
  dream-wave arm and sets `Phase = Script.HasWave(Wave+1) ? Tending : Victory`;
  wave-12 completion marks `LastRewardedWave = 12` unconditionally (GrantWaveReward
  no-ops for wave 12 since it is absent from WaveSapRewards). Defeat step when
  `SapLevel ≤ 0`. PhaseStateMachineTests 11/11 green.

## Cycle 4 — sap-only gate rework for Heartwood (red → green)

- Red: retargeted `PhaseStateMachineTests.SapOnlyWave5…` → scripted wave-5
  completion (spawn schedule: ash_moth×10 N dues 0–270 + cinderling×4 E dues
  300–390; completion pin 2677; reward 50 once; SapLevel 62 = 100 − 38), and
  the Ready-preview fact now previews scripted wave 5 (2 vents, schedules
  non-empty) plus a scripted-chain loop waves 5–11 with per-wave parks
  2677/3226/4026/4766/5716/6393/7553.
- Green: the 5b rewrite above already covers it (Heartwood has no sap-only
  waves; the sap-gate branch remains for future maps). Green on first run.

## Cycle 5 — soft-lock guard (red → green)

- Red: new `tests/Bloomfall.Sim.Tests/SoftLockGuardTests.cs` (4 facts):
  wallet==0 && no planted organisms && wave in WaveSapRewards && cumulative drip
  < cap (`wave_sap_reward` for the wave) && `sinceArm > 0 && sinceArm % 600 == 0`
  → burst of 5 sap; bursts at EVERY multiple of 600; cap stops the drip;
  counter resets on `Ready()`; planted-organisms check uses `State.Organisms`
  (not enemies).
- Green: new `src/Bloomfall.Sim/Waves/SoftLockGuard.cs` + step 7b in `Sim.cs`
  (after trickle, before next tick); transient guard counter, reset in `Ready()`;
  `Run.cs` fail-fast `soft_lock_guard` load. 4/4 green.

## Cycle 6 — season schedule (red → green)

- Red: new `tests/Bloomfall.Sim.Tests/SeasonScheduleTests.cs` (2 facts):
  season index advances per `SeasonSchedule` map load; unknown season falls back
  to the first entry.
- Green: new `src/Bloomfall.Sim/Waves/SeasonSchedule.cs` + `Sim.Seasons`/
  `Run.cs` `seasons` map wiring. 2/2 green.

## Cycle 7 — full 12-wave timeline (red → green)

- Red: new `tests/Bloomfall.Sim.Tests/WaveScriptTests.cs` (5 facts): full
  176-spawn timeline waves 1–12 (completions 309/738/1328/2068/2677/3226/4026/
  4766/5716/6393/7553/8522-Victory), rewards once each (wallet 740 after
  trickle-zeroed drain), terminal Victory (SapLevel 43, LastRewardedWave 12),
  Wave4PressureE2E planted run (transitions (289,2),(717,3),(1307,4),(2047,5),
  (2656,6); leaks 13 cinderlings/3 husks/2 corruptors/10 ash_moths; SapLevel 20;
  wallet 240; wave 6; LastRewardedWave 5; Enemies empty; window ends 2656).
- Green: Sim.cs spawn-release + completion pins verified against probe runs
  (temporary xunit facts dumping per-tick events, deleted after). Wave 9 first
  group fixed to 4767/4796/4826/…/5096. 5/5 green.

## Cycle 8 — determinism retarget (red → green)

- Red: retargeted `DeterminismTests` — `Determinism_TwoRunsWaves1To4_IdenticalState`
  heals SapLevel to 100 on every Ready arming wave ≥ 5 (leak-only drain would
  defeat at ~2264 in scripted wave 5); pins at tick 4000: wave 7,
  LastRewardedWave 6, WaveActiveSinceTick 3226, Phase Combat, SapLevel 62,
  wallet 375 (120 + 30+35+40+45+50+55), 1 enemy on field (husk spawned 3586,
  leaked 4026), corruptor rot tiles.
- Green: 2/2 green.

## Cycle 9 — churned-suite retarget (red → green)

- Red: 8 churned failures across `EconomyTests` (4) and `PhaseStateMachineTests`
  (3) after the table rewrite.
- Green: `EconomyTests.AdvanceTicksAutoReady` heals SapLevel to 100 at every
  wave-≥5 arm; pins re-derived empirically — Trickle_3600: wallet 382 (120 +
  255 rewards waves 1–6 + 7 trickle), SapLevel 90 (100 − 10 wave-7 leaks);
  Trickle_5400: wallet 511 (120 + 380 rewards waves 1–8 + 11 trickle);
  SameSeed sanity pins 382/90. PhaseStateMachineTests retargeted in cycles 3–4.
  All green.

## Verification (final)

- `dotnet build BLOOMFALL.sln` — 0 warnings, 0 errors.
- `dotnet test tests/Bloomfall.Sim.Tests` — 226/226 passed.
- `dotnet test tests/Bloomfall.Game.Tests` — 34/34 passed.
- `dotnet test tests/Bloomfall.Tool.Tests` — 57/57 passed.
- Godot smoke gate (diff touches data/): SyncData → build → headless run,
  kill after ~5 s; log must contain `Bloomfall sim tick`, no SCRIPT ERROR.

## Key empirical pins (probe-verified)

- Spawn release: wave armed at tick T via Ready releases due 0 at T+1, due d≥30
  at T+d (NOT T+d+1).
- Wave-5 planted reality: 3 of 4 cinderling escorts die in the thorn belt at
  [11,8]/[13,8]; only the last (id 51, spawned 2437) leaks at 2656. Planted
  wave-5 completion = 2656; wave 6 arms there, first husk spawns 2657.
- Wave4PressureE2E uses NO SapLevel heal: the wave-5 park at 2656 coincides with
  the last escort leak; a heal would flip the leak-attribution sapDelta
  negative. Unhealed drain (48 planted waves 1–4 + 32 wave 5 = 80) never
  defeats (wallet keeps the run alive; SapLevel 20 > 0).
- Leak damage (data/enemies.json): cinderling 2, husk 6, ash_moth 3, burrower 4,
  corruptor 3, spore_thief 2, soloist 25.
- Leak-only per-wave totals: W5 38, W6 60, W7 44, W8 42, W9 72, W10 62, W11 97,
  W12 57; waves 1–4 leak-only total 93 (SapLevel 100→7).
- Total spawns across 12 waves = 176 (6+10+10+11+14+14+13+15+22+19+25+17).

## Step 6a — manual test plan (2026-12-23)

- Wrote `PROGRESS/stories/M3-002-wave-director-twelve-waves/test-plan.md`
  (subject-revision `741e79d + 69b7efb6 + 436d4896`).
- 16 cases: TC-01…TC-13 headless `dotnet test --filter` probes pinning every AC
  (12-wave table load, Appendix B reward curve, pressure {4,8,10}, dream
  {2,6,10} emission-only, vents 1–12 + referential integrity, §10 enemy stats,
  scripted wave-5 completion 2677 replacing the sap-only gate, wave-4 terminal
  retired → Wave4PressureE2E transitions, wave-12 Victory at 8522, soft-lock
  guard 4 facts, season schedule, M3-001 phase-machine integration,
  determinism pins); TC-14 full-suite regression (226/34/57 count equality);
  TC-15 headless smoke (seed 1234, background-kill per BACKLOG-004, ticks
  60–300 + Tending park ≈309 expected); TC-16 GUI run through the full
  stale-assembly checklist (SyncData → build → editor reload → run).
- Notes recorded: BACKLOG-005 QA harness not landed (no `--qa-script` in
  src/tools — verified by grep); Boot has no Ready input, so a live 12-wave
  GUI playthrough isn't executable yet (scripted pins cover it); step-5 changes
  are uncommitted in the working tree (step 7 owns commits).
- No builds run, no commits, frontmatter/INDEX untouched.

next: step 7 (review, commit, PR) — orchestrator-owned.
## Step 6b — manual QA execution (2026-12-23)

- Env: SyncData ✓, `dotnet build BLOOMFALL.sln` 0 warnings/0 errors, branch
  sdlc/M3-002-wave-director-twelve-waves @ 741e79d (dirty tree, step 7 commits).
- done: TC-01 PASS (2/2) TC-02 PASS (3/3) TC-03 PASS (2/2) TC-04 PASS (2/2)
  TC-05 PASS (2/2) TC-06 PASS (3/3) TC-07 PASS (1/1) TC-08 PASS (2/2)
  TC-09 PASS (3/3) TC-10 PASS (4/4) TC-11 PASS (2/2) TC-12 PASS (4/4)
  TC-13 PASS (5/5) — all counts match the plan; evidence TC-NN.log.
- done: TC-14 PASS — Sim 226/226, Game 34/34, Tool 57/57 (exact baseline match);
  evidence TC-14.log.
- done: TC-15 PASS — headless seed 1234, exit 143 (SIGTERM), boot line +
  ticks 60–300, 0 SCRIPT ERROR/NullInstance; evidence TC-15.log.
- next: TC-16 GUI run + screenshot, then test-report.md.
- done: TC-16 PASS — GUI run seed 1234 (fresh process post-rebuild), boot line +
  ticks 60–300, 0 SCRIPT ERROR, exit 143; screenshot shows Heartwood grid +
  wave-1 enemy column; evidence TC-16.png + TC-16.log.
- done: test-report.md written — Verdict PASS (16/16 cases, 0 bugs).
- next: step 7 (review, commit, PR) — orchestrator-owned.

## Step 7 — review, commit, PR (2026-12-23)

- Re-verified: build 0/0; Sim 226/226, Game 34/34, Tool 57/57; headless smoke
  gate re-run (boot line + 5 tick lines, 0 SCRIPT ERROR); data ↔ res/data synced.
- Review: APPROVED — no BLOCKER/MAJOR; diff matches impl-plan cycles 1–9 and
  AC 1–10; conventions clean (Sim net8.0 zero-Godot, data-only numbers, no RNG
  draws, RunState untouched). review.md written.
- done: state set to `in test` via `storyboard set` (frontmatter + INDEX regen).
- done: commit 83e9f21 `feat(sim): wave director 12-wave Heartwood table
  (M3-002-wave-director-twelve-waves)` — 48 files incl. all story artifacts and
  QA evidence.
- done: PR https://github.com/Dmytro-Kupchenko1/towers/pull/14 opened (base
  main); CI green at review time (build-test/data-sync/godot-boot all pass).
- Not merged — night-shift foreman owns the merge.
- next: none (step 7 complete).
