---
story-key: M3-002-wave-director-twelve-waves
step: 3
subject: story.md + story-plan.md + story-evaluation.md
subject-revision: f23e258 + f45a7639 + 69b7efb6 + 3ea870dc
produced-at: 2026-12-23T00:29:09Z
---

# Implementation Plan: M3-002-wave-director-twelve-waves (TDD)

## Grounding (current code seams)

- `src/Bloomfall.Sim/Waves/WaveDirector.cs` — stub holding `CurrentWave`; no
  logic. `WaveScript`/`WaveDefinition` (WaveScript.cs) already hold
  waveNumber/pressure/sapReward/queues; `Run.cs` (lines 88–170) already builds
  a `WaveDefinition` for every wave with `vent_groups` or `composition`, so
  waves 5–12 enter the script automatically once the JSON carries them.
- `Sim.Step` (Sim.cs lines 665+): fixed order defeat → spawn → move → combat →
  corpse decay → leak → **(5b) wave completion** → defeat → trickle. 5b has
  two branches: scripted completion (queues exhausted + enemies clear → grant
  reward once → reset overfeed → park Tending) and the sap-only gate
  (`!Script.HasWave(wave)` && `SapLevel >= sap_reward`). All 12 Heartwood waves
  become scripted, so the sap-only branch goes inert on Heartwood (keep its
  shape — story-plan Risk 8).
- `Sim.Ready()` (Sim.cs 168–173): Wave++, re-anchor `WaveActiveSinceTick =
  Tick`, phase → Combat. `ReadyCommand` gates Tending-only (M3-001).
- `Run.cs` enemy-stat wiring (lines 47–79): entries lacking
  hp/leak_damage/speed_tiles_per_sec are **skipped**; `Sim.Step` silently drops
  spawns for ids without stats → ash_moth/burrower/spore_thief/soloist must
  gain rows (AC 7) or waves 5–12 spawn nothing.
- `data/enemies.json`: cinderling 20/2/3.0, husk 90/6/1.5, corruptor 50/3/1.5
  already pin exact §10 hp/leak with `$comment_*_tuning` precedent rows.
  GDD §10 exacts: ash_moth 25 HP/3 leak/"Fast"/flying; burrower 40/4/"Medium"/
  tunnels; spore_thief 30/2/"Very fast"/steals slotted organ; soloist 300/25/
  "Slow" (300 HP also Appendix B boss body).
- `data/waves/heartwood.json`: waves 1–4 pinned (M0-002/M2-003 shapes stay);
  waves 5–11 are sap-only placeholders with the linear 54/60/66/72/78/84/90
  reward (wave 8 must become 65, wave 10 → 80; wave 12 gets no `sap_reward`).
- Tests: `WaveDataTests` (JSON-shape asserts, incl. the "waves 5–11 sap-only
  + reward 30+(w-1)*6" block that must be rewritten), `WaveScriptTests`
  (`RecordSpawns` spawn-log helper, `Wave4Terminal`), `PhaseStateMachineTests`
  (`AdvanceUntilParked`/`Ready` helpers, `Wave4CompletionVictoryIsTableDriven`),
  `DeterminismTests` (dual-run RunState JSON equality; leak-only park pins
  309/738/1328/2068), `EnemyStatsDataTests`.
- No `Dream` code exists anywhere in `Bloomfall.Sim` yet — DreamEvent is new.
- ARCHITECTURE §3.6: guard wording "no Sap and no organisms, +5 Sap/10s
  (Appendix B)"; cap anchor = C.3 "capped at the wave's Sap reward"
  (story-plan AC 8 citation note: evaluator's §7.2 cite is wrong, §7 has only
  §7.1).

## AC → test map

| AC | Test(s) |
|---|---|
| 1 (12-wave table) | `WaveDataTests.Run_LoadsWaves5To12_FromData` (new); rewrite of the sap-only block in `Run_LoadsWaves2To4_FromData` |
| 2 (exact reward curve) | `WaveDataTests.RewardCurve_ExactAppendixB` (new) |
| 3 (pressure {4,8,10}) | `WaveDataTests.PressureFlags_Waves4810` (new) + `WaveScriptTests` pressure-preview assert |
| 4 (dream triggers 2/6/10) | `WaveDataTests.DreamTriggers_Waves2610` (new) + `WaveDirectorTests.DreamEvents_OnlyAfterWaves2610` (new) |
| 5 (real director, determinism) | `WaveDirectorTests.TwoRuns_IdenticalSpawnLogs1To12` + `WaveDirectorTests.All12Waves_ParkReadyProgression` (new) |
| 6 (wave 12 → Victory) | `WaveDirectorTests.Wave12Completion_Victory` (new); `PhaseStateMachineTests.Wave4CompletionVictoryIsTableDriven` rewritten to wave 12 |
| 7 (enemy stat rows) | `EnemyStatsDataTests.NewRosterRows_ExactSection10Values` (new) + `WaveDataTests.ReferentialIntegrity_WaveEnemyIdsResolveInEnemyStats` (new) |
| 8 (soft-lock guard) | `SoftLockGuardTests` (new file): burst cadence, cap, inert conditions, data-loaded params |
| 9 (season schedule) | `SeasonScheduleTests` (new file) |
| 10 (load + referential validation) | `WaveDataTests.ReferentialIntegrity_*` (new) + existing `RunDataRootTests` fail-fast pins stay green |

## TDD cycles (suite stays green between cycles)

### Cycle 1 — AC 7: enemy stat rows (data-only, no code)

**Red:** extend `tests/Bloomfall.Sim.Tests/EnemyStatsDataTests.cs` — new test
`NewRosterRows_ExactSection10Values`: load `data/enemies.json`, assert rows
- ash_moth {hp 25, leak_damage 3, speed 3.5, movement "flying"},
- burrower {hp 40, leak_damage 4, speed 2.0, movement "burrower"},
- spore_thief {hp 30, leak_damage 2, speed 4.0, movement "ground"},
- soloist {hp 300, leak_damage 25, speed 1.0, movement "ground"}.

plus a `Run`-wiring check: all four ids present in `run.Sim.EnemyStats` after
`new Run(seed, GoldenDataDir)` (this is the "silently skipped" regression pin).

**Green:** edit `data/enemies.json` — fill hp/leak_damage/speed_tiles_per_sec/
movement for the four rows (soloist also gains movement "ground"); add
`$comment_m3_002_tuning` per the M0-002/M2-003 precedent: §10 exacts are
hp/leak; speeds (3.5 Fast, 2.0 Medium, 4.0 Very fast, 1.0 Slow) are invented
tuning, M3-004 may retune without code changes. Keep `boss: true`,
`sample_rule`, `steals_slotted_organ`, `knockback_roar` keys untouched.

**Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~EnemyStatsDataTests`
then full `dotnet test tests/Bloomfall.Sim.Tests` (Run wiring now exposes the
stats; no spawn behavior changes yet since waves 5–12 aren't scripted).

### Cycle 2 — AC 1/2/3: populate the wave table (data-only + test rewrite)

**Red:** rewrite `WaveDataTests`:
- `Run_LoadsWaves2To4_FromData`: keep the waves 1–4 assertions verbatim;
  replace the "waves 5–11 sap-only, reward 30+(w-1)*6" block with per-wave
  shape asserts for 5–12 using the existing `AssertGroup` helper.
- New `Run_LoadsWaves5To12_FromData`: per-wave enemy-id→count maps equal the
  AC-1 table:
  - W5: ash_moth 10 + cinderling 4, vents N+E, sap 50
  - W6: husk 8 + cinderling 6, vent N, sap 55, `dream: true`
  - W7: burrower 5 + cinderling 6 + husk 2, vent E, sap 60
  - W8: spore_thief 4 + cinderling 8 + husk 3, N+E, sap 65, pressure
  - W9: cinderling 12 + husk 6 + ash_moth 4, N+E, sap 70
  - W10: corruptor 6 + burrower 5 + ash_moth 8, N+E, sap 80, pressure, dream
  - W11: husk 10 + cinderling 8 + ash_moth 5 + corruptor 2, N+E, sap 90
  - W12: soloist 1 + cinderling 16 (2 escort squads × 8), N+E, **no
    `sap_reward` key**, dream-free
- New `RewardCurve_ExactAppendixB`: loaded table (or `Run`-built
  `WaveSapRewards`) equals {1:30, 2:35, 3:40, 4:45, 5:50, 6:55, 7:60, 8:65,
  9:70, 10:80, 11:90}, wave 12 absent. (Wave 8 = 65 not 72; wave 10 = 80 not
  84 — the whole point of the fix.)
- New `PressureFlags_Waves4810`: flagged set == {4, 8, 10} (data `pressure`
  key; wave 11 explicitly unflagged — CONSISTENCY_AUDIT M1 / v1.3 changelog).
- New `DreamTriggers_Waves2610`: `dream: true` set == {2, 6, 10}.
- Extend `vents_by_wave` asserts to 1–12 (5–12: N+E except W6/N only, W7/E
  only, matching the vent_groups).

**Green:** edit `data/waves/heartwood.json`:
- Waves 5–12 gain `vent_groups` per story-plan Risk 2 pinned vent convention
  (enemy types in Appendix B table order; N+E waves alternate N→E→N→E:
  W5 ash_moth→N, cinderling→E; W8 spore_thief→N, cinderling→E, husk→N; W9
  cinderling→N, husk→E, ash_moth→N; W10 corruptor→N, burrower→E, ash_moth→N;
  W11 husk→N, cinderling→E, ash_moth→N, corruptor→E; W12 soloist→N due 0,
  both cinderling squads→E — squad 1 `start_due: 300` as the invented
  boss-entrance anchor, squad 2 follows the stagger convention: previous
  group's last due + 30-tick interval). Interval 30 everywhere; dues
  `start_due + i × spawn_interval_ticks` (M2-003 shape, unchanged).
- Fix rewards: 5→50, 6→55, 7→60, 8→65, 9→70, 10→80, 11→90.
- `pressure: true` on 8 and 10; `dream: true` on 2, 6, 10.
- Extend `$comment` with the M3-002 pins (vent alternation + W12 entrance
  anchor flagged as invented tuning, M0-002 precedent).
- No Run.cs change needed — its loop already turns every composition wave into
  a `WaveDefinition`; wave 12's missing `sap_reward` already defaults to 0 in
  the loader (line 104–106) and is absent from `WaveSapRewards`.

**Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveDataTests`,
then full suite. Expected churn: `WaveScriptTests.Wave4Terminal`,
`PhaseStateMachineTests.SapOnlyWave5CompletesOnSapGate_LockedUntilTendingReady`
and `Wave4CompletionVictoryIsTableDriven`, and `DeterminismTests` park pins
(309/738/1328/2068 + wave-5-armed tail) now see scripted waves 5+ — update
those assertions in this cycle to the new schedule (compute the new leak-only
park ticks from the spawn schedule; keep the same dual-run methodology).

### Cycle 3 — AC 10: referential integrity (test-only + tiny loader check)

**Red:** new `WaveDataTests.ReferentialIntegrity_WaveTable`:
- every enemy id in the wave table (all 12 waves, all groups) exists in
  `data/enemies.json` **with hp/leak_damage/speed_tiles_per_sec** (the
  "silently skipped spawn" trap — assert the full stat triple, not just id
  presence);
- every vent id in the wave table exists in `data/maps/heartwood.json` vents;
- `vents_by_wave` keys cover 1–12 and agree with the vent_groups.

**Green:** data is already correct from Cycle 2 if written to spec; if the
test finds a gap, fix the JSON. No production code expected.

**Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveDataTests` + full suite.

### Cycle 4 — AC 5: real WaveDirector + spawn-log determinism

**Red:** new `tests/Bloomfall.Sim.Tests/WaveDirectorTests.cs`:
- `TwoRuns_IdenticalSpawnLogs1To12`: two `new Run(seed: 1234, GoldenDataDir)`
  runs, trickle zeroed, `BeginWave`, auto-Ready on park (the
  `WaveScriptTests.AutoReady` pattern); record the spawn log (enemy id, vent
  id, release tick, wave) via the `WaveScriptTests.RecordSpawns` pattern for
  the full 12-wave span; assert log equality across runs and non-trivial
  length (every wave contributes spawns, including W5 ash_moth and W12
  soloist + escorts). No RNG draws exist in M3-002 spawns — equality is
  deterministic by construction; the test is the regression pin.
- `All12Waves_ParkReadyProgression`: drive waves 1–11 through
  park → `ReadyCommand` → Combat for each wave (assert Wave == n, phase
  Tending at park, phase Combat + Wave == n+1 after Ready, anchor == park
  tick); waves 5–11 complete via queue exhaustion + enemy clear (assert
  `Script.HasWave(n)` is now true for all 12 — the sap-only gate is inert;
  Story-plan Risk 8 pin: assert completion happens with `SapLevel` below the
  old sap-gate thresholds, proving the scripted branch fired).
- Soloist/wave-12 clearing uses inline `EnemyStats` per story-plan Risk 4
  (tests may swap `sim.EnemyStats` or plant lethal organisms; do not mutate
  shipped data in tests).

**Green:** `WaveDirector.cs` stub → real director: holds the `WaveScript`,
exposes `CurrentWave` (delegating to `Sim.State.Wave` semantics), and takes
the run's `Rng` in the constructor for future named-stream use (unused in
M3-002 — no draws; keeps §3.14 seam open). Wire it from `Run.cs`
(`sim.Director = new WaveDirector(sim.Script, rng)` or equivalent property on
`Sim`; keep `WaveScript` as the data holder — the director owns arming
semantics, the script owns the table). Minimal: the director adds no behavior
Sim doesn't already have; its value is the seam AC 5 names. Update
`WaveScriptTests.Wave4Terminal` → rename/retarget to `Wave12Terminal` (wave 4
now parks and Ready arms wave 5; terminality moves to wave 12 via
`!Script.HasWave(13)`).

**Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveDirectorTests` +
full suite (WaveScriptTests/PhaseStateMachineTests/DeterminismTests churn
lands here if not already fixed in Cycle 2).

### Cycle 5 — AC 4: dream trigger events

**Red:** extend `WaveDirectorTests` — `DreamEvents_OnlyAfterWaves2610`: drive
waves 1–12 to completion (auto-Ready); assert exactly three dream emissions
with `AfterWave` ∈ {2, 6, 10} and none for any other wave. Sink: a transient
Sim-level list (`Sim.DreamEvents`, not RunState — story-plan Touchpoints
prefers transient for M3-002; no RunState field added).

**Green:**
- `src/Bloomfall.Sim/Waves/DreamEvent.cs` (new): `public sealed record
  DreamEvent(int AfterWave)` per ARCHITECTURE §2.
- `WaveScript.cs`: `WaveDefinition` gains `bool Dream` (ctor param, additive);
  `Run.cs` loads the data `dream` key (same optional-key pattern as `pressure`,
  default false).
- `Sim.cs` step (5b) scripted-completion branch: after the reward/park block,
  if `completingWave.Dream` → `DreamEvents.Add(new DreamEvent(State.Wave))`.
  Emission happens once (guarded by the same `Wave > LastRewardedWave` one-shot
  gate), before the Tending park. Pure list append, no RNG.
- Wave 12 (no dream, no reward): emission skipped naturally; Victory branch
  (Cycle 6) owns its phase.

**Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveDirectorTests` + full suite.

### Cycle 6 — AC 6: wave 12 → Victory

**Red:** in `WaveDirectorTests` — `Wave12Completion_Victory`: clear waves
1–11 (auto-Ready), then drive wave 12 (inline stats so the soloist + 16
cinderlings die or leak; soloist leak 25 vs SapLevel 100 means a leak-only run
survives wave 12 — pin the arithmetic) → assert `Phase == RunPhase.Victory`,
`Wave == 12`, no Tending park, `Script.HasWave(13)` false, and `ReadyCommand`
after Victory rejects PhaseIllegal (M3-001 gate regression). Rewrite
`PhaseStateMachineTests.Wave4CompletionVictoryIsTableDriven` →
`..._Wave12VictoryIsTableDriven`: wave 4 parks Tending at its pin (no longer
terminal), the truncated-script shape stays as-is (single-wave script still
parks Tending — Victory is wave-table-driven only for the full Heartwood
table via `HasWave(wave + 1)`).

**Green:** `Sim.cs` step (5b) scripted-completion branch: before the generic
Tending park, add
`if (!Script.HasWave(State.Wave + 1)) { GrantWaveReward(State.Wave); State.LastRewardedWave = State.Wave; State.Phase = RunPhase.Victory; }`
— `GrantWaveReward` is a safe no-op for wave 12 (absent from `WaveSapRewards`,
existing contract line 142–146). Keep overfeed-reset semantics coherent
(Risk 7): reset the counter on the Victory transition too (mirrors Tending
entry) or document why Victory needs no reset — pin the choice in a test
assert. Defeat check (6) runs after and cannot fire on the Victory tick unless
SapLevel hit 0 the same tick — order stays defeat-after-park as today; assert
the wave-12 pin handles the leak-only drain (SapLevel > 0 at completion).

**Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveDirectorTests` +
`--filter FullyQualifiedName~PhaseStateMachineTests` + full suite.

### Cycle 7 — AC 8: soft-lock guard

**Red:** new `tests/Bloomfall.Sim.Tests/SoftLockGuardTests.cs` (helper: real
`Run` on GoldenDataDir, trickle zeroed, wallet forced to 0 via
`run.Sim.State.Sap.Spend`/direct field set, no organisms planted):
- `Guard_Drips5SapEvery600Ticks`: Combat, wallet 0, no organisms → +5 lands
  at tick 600, 1200, … (assert the exact ticks; guard is Combat-only and
  mid-wave).
- `Guard_StopsAtWaveSapReward`: cumulative drip for the current wave halts at
  that wave's `sap_reward` (e.g. wave 1: cap 30 → six bursts max; wave 11: cap
  90). Cap resets per wave (the anchor is C.3's per-wave income cap).
- `Guard_InertConditions`: organisms present → no drip; wallet > 0 → no drip;
  wave 12 (no `sap_reward`) → inert; non-Combat phase → inert (Tending frozen).
- `Guard_ParamsLoadedFromData`: `Run` exposes the guard config loaded from
  `data/waves/heartwood.json` `soft_lock_guard` — no C# constants (assert
  sap_per_burst == 5, period_ticks == 600 from the loaded config).
- Cap bookkeeping: cumulative-per-wave drip counter is transient Sim state or
  derived (wallet gained via guard since wave arm) — keep it out of RunState
  unless needed; if it must survive checkpoints later, that is M3-003.

**Green:**
- `data/waves/heartwood.json`: add
  `"soft_lock_guard": { "sap_per_burst": 5, "period_ticks": 600, "cap": "wave_sap_reward" }`
  (map-scoped; `$comment` cites Appendix B + C.3 cap anchor and the §7.2
  citation discrepancy note).
- `src/Bloomfall.Sim/Waves/` (or Economy-adjacent per ARCHITECTURE §2): small
  `SoftLockGuard` record/class loading the three params; `Run.cs` wires it
  from the waves JSON (fail-fast on missing keys like the rest of the loader).
- `Sim.cs`: new pinned step slot — guard step after trickle (7), Combat-only:
  if `wallet == 0 && organisms.Count == 0 && guard active && wave has a
  sap_reward && cumulative wave drip < cap` and `Tick - WaveActiveSinceTick`
  crosses a multiple of `period_ticks` → `State.Sap.Grant(sap_per_burst)`,
  add to the per-wave cumulative counter (reset on wave arm/Ready). Integer
  arithmetic only, no RNG.

**Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~SoftLockGuardTests` + full suite.

### Cycle 8 — AC 9: season schedule

**Red:** new `tests/Bloomfall.Sim.Tests/SeasonScheduleTests.cs`:
- `Heartwood_ResolvesEternalSummerFixed`: `SeasonSchedule` from
  `data/maps/heartwood.json` `"seasons": "fixed"` → EternalSummer, fixed bias;
  no turn scheduled at wave 4/8 boundaries.
- `NoSeasonTurnOnWaveCompletion`: drive wave 4 and wave 8 completions → no
  season-turn event/state change (schedule is inert on Heartwood; structure
  supports other maps' biases per §11 but nothing fires here).

**Green:**
- `src/Bloomfall.Sim/Waves/SeasonSchedule.cs` (new, minimal per ARCHITECTURE
  §2/§3.10): resolves the map's `seasons` bias (fixed → Eternal Summer, no
  turns); `Run.cs` loads it from the map JSON and exposes it (e.g.
  `sim.Seasons`). No RunState field in M3-002 (inert schedule; season state
  lands with the season-turn systems).
- `Sim.cs`: no step changes — the schedule is queried, not stepped, on
  Heartwood.

**Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~SeasonScheduleTests` + full suite.

### Cycle 9 — final regression + Godot smoke (manual, optional)

- Full: `dotnet build BLOOMFALL.sln` then `dotnet test tests/Bloomfall.Sim.Tests`.
- Godot side stays compiling: `Boot.cs`/HUD previews unchanged in shape
  (`WavePreview` still carries VentId/Composition; waves 5–11 previews now
  carry non-empty vent lists — the "sap-only waves carry empty vent list" doc
  comment in WavePreview.cs gets updated, no shape change).
- Manual smoke (GUI/headless), per AGENTS.md stale-assembly checklist:
  1. `dotnet run --project tools/SyncData` (copies `data/` → `src/Bloomfall.Game/res/data`)
  2. `dotnet build BLOOMFALL.sln`
  3. restart/reload the Godot editor (Build → Reload Current Project) — a stale
     in-memory assembly is the #1 cause of false GUI verdicts
  4. headless smoke with the no-`timeout` workaround (BACKLOG-004):
     `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . & pid=$!; sleep 5; kill $pid`
     — expect clean boot, `_Draw`, sim progress, no crash; wave transitions
     execute without exceptions.
- Optional GUI run: same binary without `--headless`, watch waves 1–4 spawn/
  park/Ready and the HUD preview.

## Ordering rationale

Cycles 1–3 are data-only (no production code), so the suite churn stays
contained to the test files that assert the old placeholder shapes. Cycle 4
makes the director real; 5–6 add the two Sim.Step behaviors (dream emission,
Victory branch) as separate red-green pairs so each Sim.cs edit is one AC.
7–8 are independent leaf systems (guard, season) that touch Sim.Step only in
their own pinned slots. The suite is green after every cycle.

## Constraints checklist

- All numbers in `data/` JSON: compositions, rewards, guard params (5/600/
  cap), enemy stats — zero C# literals for these.
- `Bloomfall.Sim` stays zero-Godot (all new files are plain C#).
- Determinism: no RNG draws added in M3-002; `WaveDirector` accepts the run
  `Rng` for future named streams (§3.14 seam only). Spawn schedule is
  deterministic by construction; dual-run spawn-log test pins it.
- `RunState` stays serializable: no new fields required (dream events and
  guard cumulative counter are transient Sim-level for M3-002; snapshot/
  restore is M3-003).
- No transcendentals; guard uses integer tick arithmetic only.
- Branch: `sdlc/M3-002-wave-director-twelve-waves`.

## Verification commands

- Build: `dotnet build BLOOMFALL.sln`
- Tests: `dotnet test tests/Bloomfall.Sim.Tests`
  (single test: append `--filter FullyQualifiedName~<Name>`)
- Data sync before any Godot run: `dotnet run --project tools/SyncData`
- Headless smoke: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . & pid=$!; sleep 5; kill $pid`