---
story-key: M2-003-corruptor-rot-wave-four
step: 3
subject: story.md + story-plan.md + story-evaluation.md
subject-revision: 08a22ea + 7541b3cf + 0faeb0b9 + a144e901
produced-at: 2026-12-22 14:32
---

# Implementation Plan: M2-003-corruptor-rot-wave-four

Night-shift mode: all ambiguities resolved per repo docs (GDD §7/§10, ARCHITECTURE
§3.4/§3.6, Appendix B, story-plan pins) — no human questions. Test names are
compact/contiguous (spaced names break `--filter`, M2-002 knowledge).

## Criterion → test map

| AC | Tests (file → test name) |
|----|--------------------------|
| 1. Enemy stats in `data/enemies.json` | `EnemyStatsDataTests` (new, tests/Bloomfall.Sim.Tests) → `Run_LoadsHuskCorruptorStats` (husk {90, 6, 1.5f, ground, no poison}; corruptor {50, 3, 1.5f, ground, soil_poison}; cinderling unchanged {20, 2, 3.0f, ground}); `Run_WaveEnemyIdsHaveStats` (data integrity: every enemy id in every wave with a composition has stats) |
| 2. Corruptor walk-poison | `CorruptorPoisonTests` (new) → `CorruptorPoison_LaysRotOnTileTransition` (rot tiles with `Source = "corruptor"` on traversed tiles, Compost + Fertility unchanged); `CorruptorPoison_IdempotentOnRotTile` (no duplicate on already-rot tile); `CorruptorPoison_NoCompostNoFertility` (wallet deltas zero) |
| 3. `RotTile.Source` + sickle branch | `HarvestSourceTests` (new) → `Harvest_CorpseRotPays12` (source corpse → +12 Compost, +0 Fertility — M2-001/M2-002 behavior unchanged); `Harvest_CorruptorRotPays0` (source corruptor → cleared, +0 Compost); `Harvest_CorruptorRotCleared` (tile no longer rot) |
| 4. Rot bloom rule | `RotBloomTests` (new) → `RotBloom_AboveThreshold_ConvertsPile` (fertility 0.65 + fresh pile + one step → rot Source="corpse", Compost +0, Fertility +0, latch set); `RotBloom_AtOrBelowThreshold_PileSurvives` (0.6 → pile survives); `RotBloom_BypassesDecayTimers` (fresh pile blooms immediately, no 45 s/90 s wait); `RotBloom_LatchFiresOnce` (`FirstRotBloomFired` one-shot) |
| 5. Waves 2–4 data pinned | `WaveDataTests` (new) → `Run_LoadsWaves2To4_FromData` (vents per group, dues 0/30/…/210 + pairs 180/210 wave 2; husks 180/210/240/270 wave 3; corruptors 240/270/300 wave 4; rewards 35/40/45; `pressure: true` wave 4 only; `vents_by_wave` populated 1–4); wave 1 unchanged covered by `WaveOneLoopTests` regression pins (Cycle 6) |
| 6. Minimal sim-side wave script | `WaveScriptTests` (new) → `WaveScript_Waves1To4_ExactSpawns` (spawn ticks/types/vents per AC 5, pairs same-tick); `WaveScript_RewardsOnceEach` (+30/+35/+40/+45 granted exactly once); `WaveScript_WaveProgression` (State.Wave 1→2→3→4); `WaveScript_Wave4Terminal` (State.Wave ends at 4, no wave-5 activation, reward not re-granted) |
| 7. Wave 4 end-to-end (pressure) | `WaveScriptTests` → `Wave4PressureE2E` (scripted Bulb+Thorn combat: spawn set from vent_east at pinned dues, leak math cinderling 2 / corruptor 3 off SapLevel, +45 Sap exactly once, wave completes with every enemy dead or leaked) |
| 8. Fertility crosses 60% → bloom | `RotBloomTests` → `RotBloom_DriveFertilityViaDecayGrants` (unit: 11 fresh piles decay at 45 s → +0.44 Fertility → 0.64 > 0.6 → bloom conversion via the decay grants, no manual fertility set). Empirical crossing wave = QA observation only (story-plan AC 8, Risk 2) |
| 9. Determinism | `DeterminismTests` (new) → `Determinism_TwoRunsWaves1To4_IdenticalState` (two `Run(seed: 1234, golden data)` driven through waves 1–4; `JsonSerializer` equality of final `RunState` — spawn ticks, rot tiles + sources, wallets, SapLevel) |
| 10. Boot/GUI progression (manual) | Manual gate (Cycle 10): `dotnet build BLOOMFALL.sln`; both xunit suites green; Godot headless smoke (no SCRIPT ERROR, waves progress); GUI run with stale-assembly checklist watching waves 1→4 + corruptor rot trail + bloom beat |

## TDD cycles

### Cycle 1: Enemy stats data + SoilPoison flag (AC 1)
- Failing test: new `tests/Bloomfall.Sim.Tests/EnemyStatsDataTests.cs` —
  `Run_LoadsHuskCorruptorStats`: `new Run(seed: 1234, dataRoot: golden)` →
  `Sim.EnemyStats["husk"]` = {Hp 90, LeakDamage 6, SpeedTilesPerSec 1.5f,
  Movement "ground", SoilPoison false}; `["corruptor"]` = {50, 3, 1.5f, "ground",
  true}; cinderling pin {20, 2, 3.0f, "ground", false}. Red: husk/corruptor lack
  hp/leak_damage/speed_tiles_per_sec in `data/enemies.json` → loader skips them.
  `Run_WaveEnemyIdsHaveStats`: every enemy id in every wave carrying a
  composition exists in `EnemyStats` (trivially true until Cycle 5 data lands;
  becomes the real integrity pin then).
- Minimal implementation:
  - `src/Bloomfall.Sim/Entities/Enemy.cs` — `EnemyStats` record gains trailing
    optional `bool SoilPoison = false` (additive-trailing, `Movement` precedent,
    M1-003).
  - `src/Bloomfall.Sim/Run.cs` — enemy-stats parse reads optional
    `soil_poison` (default false when absent).
- Data changes: `data/enemies.json` — husk gains
  `"hp": 90, "leak_damage": 6, "speed_tiles_per_sec": 1.5, "movement": "ground"`;
  corruptor gains `"hp": 50, "leak_damage": 3, "speed_tiles_per_sec": 1.5,
  "movement": "ground"` (corruptor already carries `"soil_poison": true`).
  `$comment` documents the invented 1.5 tiles/sec "Slow" tuning (half cinderling's
  invented-tuned 3.0), per the M0-002 `$comment_m0_tuning` precedent.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~EnemyStatsDataTests`
  red → green; then `dotnet test tests/Bloomfall.Sim.Tests` green.

### Cycle 2: RotTile.Source + harvest source branch (AC 3)
- Failing test: new `tests/Bloomfall.Sim.Tests/HarvestSourceTests.cs` —
  `Harvest_CorpseRotPays12`: Run with `Sim.Spawns`-equivalent disabled (Cycle 6
  renames to `Script`; here set `run.Sim.Spawns = null` per existing test
  convention), add `RotTile { Tile = [12,5], Source = "corpse" }`, Combat phase,
  `HarvestCorpsePile([12,5])` → success, Compost +12
  (`CorpsePile.SickleBanksCompost`), Fertility +0.
  `Harvest_CorruptorRotPays0`: same with `Source = "corruptor"` → success,
  Compost +0. `Harvest_CorruptorRotCleared`: rot tile removed from
  `State.RotTiles`. Red: `Source` field does not exist yet; branch pays 12
  unconditionally.
- Minimal implementation:
  - `src/Bloomfall.Sim/Entities/RotTile.cs` — add serializable
    `public string Source { get; set; } = "corpse";` (default preserves
    M2-001/M2-002 behavior: all existing rot is corpse-source).
  - `src/Bloomfall.Sim/Core/Sim.cs` — `HarvestCorpsePile` block (2b) branches on
    `Source`: `"corpse"` (or anything not `"corruptor"`) → remove +
    `Grant(SickleBanksCompost)` (unchanged); `"corruptor"` → remove, no payout
    (§10 "pure hazard"). Maw eating (Sim.cs ~518 loop) untouched — eats all rot
    12 × 1.5 regardless of source (story-plan Out).
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~HarvestSourceTests`
  red → green; full suite green (existing rot tests use the default "corpse").

### Cycle 3: Corruptor walk-poison (AC 2)
- Failing test: new `tests/Bloomfall.Sim.Tests/CorruptorPoisonTests.cs` —
  setup pattern: `Run(seed: 1234, golden)`, Phase=Combat, `Script/Spawns = null`,
  inject a corruptor at vent_east tile [23,8] via `Sim` spawn seam (same direct
  construction EnemyMarchTests uses).
  `CorruptorPoison_LaysRotOnTileTransition`: advance ticks; each time the
  corruptor crosses into a new tile, that tile gains a RotTile with
  `Source = "corruptor"` (assert traversed tiles along the east lane carry rot).
  `CorruptorPoison_IdempotentOnRotTile`: laying rot on an already-rot tile does
  not duplicate the entry. `CorruptorPoison_NoCompostNoFertility`: Compost and
  Fertility wallets unchanged while poisoning (pure hazard).
- Minimal implementation:
  - `src/Bloomfall.Sim/Entities/Enemy.cs` — add tile-tracking field for the
    current tile (spawn initializes it; serializable like the rest of Enemy).
  - `src/Bloomfall.Sim/Core/Sim.cs` movement block (tile-crossing loop) — after
    the tile changes, if the enemy's stats carry `SoilPoison`, add
    `RotTile { Tile = newTile, Source = "corruptor" }` unless a rot tile already
    exists at that tile. No timer constant (tile-transition trigger needs none,
    AC 2).
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~CorruptorPoisonTests`
  red → green; full suite green.

### Cycle 4: Rot bloom rule + threshold key (AC 4, AC 8 mechanics)
- Failing test: new `tests/Bloomfall.Sim.Tests/RotBloomTests.cs` —
  `RotBloom_AboveThreshold_ConvertsPile`: fertility set 0.65, fresh pile, one
  `Sim.Advance` → pile converted to `RotTile { Source = "corpse" }`, Compost +0,
  Fertility +0 (payout lives in the safe band), `State.FirstRotBloomFired` true.
  `RotBloom_AtOrBelowThreshold_PileSurvives`: fertility 0.6 → pile survives as a
  pile (strict `>` threshold). `RotBloom_BypassesDecayTimers`: pile age 0 s
  (well under 45 s decay) blooms on the first tick above threshold.
  `RotBloom_LatchFiresOnce`: latch is one-shot (set on first bloom; subsequent
  ticks do not re-fire).
  `RotBloom_DriveFertilityViaDecayGrants` (AC 8): 11 fresh piles, advance 2700
  ticks (45 s) → decay pass grants +0.04 × 11 = +0.44 Fertility (0.2 → 0.64 >
  0.6) → bloom pass converts the piles to corpse-source rot the same tick, no
  bloom payout; Compost = starting + 11 × 8 decay grants.
- Minimal implementation:
  - `data/fertility.json` — add required key `"rot_bloom_threshold": 0.6`.
  - `src/Bloomfall.Sim/Economy/EconomyConfig.cs` — `RotBloomThreshold` (double),
    required key `rot_bloom_threshold`, fail-fast
    `rot_bloom_threshold_missing` (M0-001 contract). Validation order pinned:
    trickle → starting_sap → starting_fertility → **rot_bloom_threshold** →
    corpse_pile → maw → bands → feeding — the new key slots after the
    starting-state keys so `EconomyConfig_MissingKeys_FailFast` /
    `Run_MissingStartingKeys_FailFast` (`starting_sap_missing`) fixtures still
    fire first.
  - `src/Bloomfall.Sim/Core/RunState.cs` — add serializable
    `bool FirstRotBloomFired` (default false).
  - `src/Bloomfall.Sim/Economy/CorpseDecaySystem.cs` — `Step` gains the threshold
    (parameter or config pass-through); new bloom pass: while
    `state.Fertility.Value > threshold`, every corpse pile converts to
    `RotTile { Tile, Source = "corpse", AgeSeconds = 0 }`, bypassing the 45 s
    decay and 90 s rot timers, paying no decay Compost and no Fertility; first
    firing sets `FirstRotBloomFired`. Placement: after the decay-grant pass,
    before the rot-conversion pass (so a same-tick decay crossing blooms
    immediately).
  - `src/Bloomfall.Sim/Core/Sim.cs` — hold the threshold (wired from Run like
    `CorpsePile`/`Maw`), pass to `CorpseDecaySystem.Step`.
  - `src/Bloomfall.Sim/Run.cs` — wire `sim.RotBloomThreshold = economy.RotBloomThreshold`.
  - Fixture updates (Risk 6 / AC 10 pins):
    - `tests/Bloomfall.Sim.Tests/EconomyTests.cs` line ~135
      `EconomyConfig_LoadsGoldenData` — add `Assert.Equal(0.6, config.RotBloomThreshold)`.
    - Line ~257 (`EconomyConfig_MissingCorpsePileKey_FailFast`), ~283 (noMaw),
      ~289 (noBands), ~295 (badBand), ~428 (`Run_TrickleRate_ReadsFromData`) —
      each fixture carries every key ahead of the new one but lacks
      `rot_bloom_threshold`; add `"rot_bloom_threshold": 0.6` so the intended
      rule ids (`corpse_pile_key_missing`, `maw_missing`,
      `fertility_bands_missing`, `fertility_bands_invalid`) still fire.
    - Line ~385 (`Run_MissingStartingKeys_FailFast`) and the ~159/167/174
      partial fixtures need no change (they fail on starting-state keys before
      the bloom check).
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~RotBloomTests`
  red → green; full suite green (EconomyConfig pins included).

### Cycle 5: Waves 2–4 data (AC 5)
- Failing test: new `tests/Bloomfall.Sim.Tests/WaveDataTests.cs` —
  `Run_LoadsWaves2To4_FromData`: golden data → waves 2–4 carry the pinned
  shapes: wave 2 = 8 vent_north cinderlings at dues 0/30/…/210 (6 singles +
  2 pair-members) + 2 vent_east cinderlings at dues 180/210 (pairs release
  same-tick), `sap_reward: 35`; wave 3 = 6 vent_north cinderlings dues
  0/30/…/150 + 4 vent_north husks dues 180/210/240/270, `sap_reward: 40`;
  wave 4 = 8 vent_east cinderlings dues 0/30/…/210 + 3 vent_east corruptors
  dues 240/270/300, `sap_reward: 45`, `pressure: true`; `vents_by_wave`
  populated for waves 1–4 (1: N; 2: N+E; 3: N; 4: E); waves 5–11 stay
  sap-only placeholders. Red: current data has waves 2–11 as linear placeholders
  and `vents_by_wave: {}`.
- Data changes: `data/waves/heartwood.json` —
  - Wave 1 unchanged (regression guard).
  - Waves 2–4 rewritten with a `vent_groups` shape (new key; loader supports it
    alongside the legacy single-`vent` shape wave 1 keeps):
    ```json
    { "wave": 2, "sap_reward": 35,
      "vent_groups": [
        { "vent": "vent_north", "start_due": 0, "spawn_interval_ticks": 30,
          "composition": [{ "enemy": "cinderling", "count": 8 }] },
        { "vent": "vent_east", "start_due": 180, "spawn_interval_ticks": 30,
          "composition": [{ "enemy": "cinderling", "count": 2 }] } ] }
    ```
    Wave 3: two vent_north groups — cinderlings `start_due: 0` count 6, husks
    `start_due: 180` count 4 (interval 30 → dues 180/210/240/270), reward 40.
    Wave 4: two vent_east groups — cinderlings `start_due: 0` count 8,
    corruptors `start_due: 240` count 3, `"pressure": true`, reward 45.
    Dues = `start_due + i × spawn_interval_ticks` per composition entry (wave-1's
    0-indexed i × interval convention extended).
  - `vents_by_wave` populated 1–4; waves 5–11 untouched placeholders.
  - `$comment` documents the invented dues/interval pattern (wave-1's 30-tick
    interval extended) and the split-pair reading (10 cinderlings = 6 singles +
    2 pairs, story-plan Risk 1 pin).
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveDataTests`
  red → green; full suite green (Run's wave-1-only parse still ignores the new
  groups until Cycle 6).

### Cycle 6: WaveScript + Sim/Run wiring + wave-1 regression pins (AC 6, Risks 4/5)
- Failing tests:
  - New `tests/Bloomfall.Sim.Tests/WaveScriptTests.cs` —
    `WaveScript_Waves1To4_ExactSpawns`: headless `Run(seed, golden)` driven with
    scripted combat (WaveOneLoopTests pattern); record every spawn (tick, enemy
    id, vent tile) — wave 1 ticks [1, 30, 60, 90, 120, 150] vent_north; wave 2
    activates at wave-1 completion tick T2c → spawns at T2c+1, T2c+30, …,
    T2c+150 (N), T2c+180/+210 pairs (N+E same tick); wave 3/4 likewise per AC 5
    (relative dues). `WaveScript_RewardsOnceEach`: wallet deltas +30 at wave-1
    completion, +35 wave-2, +40 wave-3, +45 wave-4, each exactly once.
    `WaveScript_WaveProgression`: `State.Wave` 1→2→3→4 at completions.
    `WaveScript_Wave4Terminal`: after wave-4 completion `State.Wave` stays 4
    (no wave 5 in script), no further spawns, reward not re-granted.
    Red: no `WaveScript` exists; `Sim.Spawns` is a single queue.
  - Update `tests/Bloomfall.Sim.Tests/WaveOneLoopTests.cs` pins (Risk 5): wave 1
    completes at tick 289 (last removal E6) → +30 granted sim-side,
    `State.Wave = 2`, wave 2 activates at 289 → wave-2 spawns at ticks 290/320
    inside the 340-tick window (pairs at 469/499 outside). New pins:
    `spawnTicks = [1, 30, 60, 90, 120, 150, 290, 320]`; at tick 340
    `State.Enemies.Count = 2` (two marching wave-2 cinderlings, first wave-2 kill
    ~tick 389 outside the window); Sap wallet 70 (120 − 80 planting + 30 reward;
    trickle 0.708 < 1.0 never crosses); SapLevel 98, pile pins ([12,7] 5 members
    age 143/60), kill/leak pins ((100,[12,5]), (149,[12,6]), (197,[12,6]),
    E4 240/[12,7], E6 289/[12,7], leak E5 (279,2)), organisms 2, projectiles
    empty, totalTicks 340 — all unchanged.
- Minimal implementation:
  - New `src/Bloomfall.Sim/Waves/WaveScript.cs` — wave definitions:
    `{ int WaveNumber, bool Pressure, int SapReward, IReadOnlyList<SpawnQueue> Queues }`;
    `WaveScript` exposes `TryGetActive(int wave, out WaveDefinition)` and
    `HasWave(int)`. `SpawnQueue` stays single-vent, gains additive
    `public bool IsExhausted => _pending.Count == 0;` (WaveDirector.cs stub
    untouched for M3-002).
  - `src/Bloomfall.Sim/Waves/SpawnQueue.cs` — `IsExhausted` only.
  - `src/Bloomfall.Sim/Core/RunState.cs` — serializable wave-script position:
    `long WaveActiveSinceTick` (default 0 — wave 1 activates at tick 0) and
    `int LastRewardedWave` (default 0; one-shot gate so wave-4 terminality does
    not re-grant).
  - `src/Bloomfall.Sim/Core/Sim.cs` — replace `Spawns` (Sim.cs:26) with
    `WaveScript? Script` (null = no spawns, mirroring old `Spawns = null`).
    `Step` spawn block: for every queue of the active wave's definition,
    `ReleaseDue(Tick - State.WaveActiveSinceTick)`, spawning at each queue's
    `VentTile` (unknown-type skip stays). Completion check pinned after leak
    resolution in `Step`: active definition exists AND all its queues
    `IsExhausted` AND `State.Enemies` empty AND `State.Wave > LastRewardedWave`
    → `GrantWaveReward(State.Wave)`, `LastRewardedWave = State.Wave`; if
    `HasWave(State.Wave + 1)` → `State.Wave++`, `WaveActiveSinceTick = Tick`
    (next wave's first spawn lands the following tick, since the spawn block
    already ran this tick); wave 4 terminal → stays 4.
  - `src/Bloomfall.Sim/Run.cs` — the wave-1-only block (Run.cs:76–108) becomes
    script-shaped: parse every wave carrying a composition; legacy single-`vent`
    shape (wave 1) → one queue, dues i × interval; `vent_groups` shape →
    per-group queue with dues `start_due + i × interval`, vent id → tile via
    `vent_id_unknown` fail-fast; build `WaveScript`; `WaveSapRewards` from all
    waves with `sap_reward` (unchanged). `sim.Script = script`.
  - Test call sites (Risk 5 breaking change): `EnemyMarchTests.cs:107,237`
    build a one-wave `WaveScript` directly instead of `sim.Spawns = new
    SpawnQueue(...)`; `Spawns = null` → `Script = null` at CorpseDecayTests:37/469,
    ToolBeltTests:48, CorpsePileTests:39, CombatTests:163.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveScriptTests`
  red → green; `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~WaveOneLoopTests`
  green with updated pins; full suite green — `RunDataRootTests` stays green
  unchanged (wave 1 completes at tick 309 where the march test ends; wave 2's
  first spawn is tick 310, `Enemies` empty at 309 holds; wallet/wave unpinned —
  if a Sap.Amount pin surfaces, add +30).

### Cycle 7: Wave 4 end-to-end pressure wave (AC 7)
- Failing test: `tests/Bloomfall.Sim.Tests/WaveScriptTests.cs` →
  `Wave4PressureE2E`: `Run(seed: 1234, golden)`, Phase=Combat, plant Bulb+Thorn
  on the east lane (WaveOneLoopTests planting precedent), drive through waves
  1–4 to terminal. Assert: wave-4 spawn set = 8 cinderlings + 3 corruptors from
  vent_east [23,8] at relative dues 0/30/…/210 + 240/270/300; leaks deduct
  leak damage from SapLevel (cinderling 2, corruptor 3 — GDD §10):
  `SapLevel = 100 − 2 × leakedCinderlings − 3 × leakedCorruptors` (exact counts
  from the scripted run); +45 Sap granted exactly once (wallet delta + terminal
  `LastRewardedWave = 4`); wave completes with every enemy dead or leaked
  (`Enemies` empty at completion).
- Minimal implementation: none expected beyond fixes the e2e surfaces (spawn
  vent tiles, relative-dues release). If corruptor leak timing exposes a
  movement-block gap, fix there — no new systems.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~Wave4PressureE2E`
  red → green; full suite green.

### Cycle 8: Determinism waves 1–4 (AC 9)
- Failing test: new `tests/Bloomfall.Sim.Tests/DeterminismTests.cs` →
  `Determinism_TwoRunsWaves1To4_IdenticalState`: two `Run(seed: 1234, golden)`
  with identical inputs (no planting — leak-only is fine: total SapLevel drain
  12+20+36+25 = 93 → 7, no defeat), driven to wave-4 terminal (cap ~4000 ticks);
  `JsonSerializer.Serialize` both final `RunState`s and assert equality —
  spawn history, rot tiles + sources (corruptor trail from Cycle 3), wallets,
  SapLevel, `WaveActiveSinceTick`, `LastRewardedWave`, `FirstRotBloomFired`.
- Minimal implementation: none expected (poison/bloom/script are pure
  arithmetic over list order, §3.14). Fix any ordering nondeterminism surfaced.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~DeterminismTests`
  red → green; full suite green.

### Cycle 9: Retire WaveRewardGate + generalize Boot kickoff (AC 10, Risk 4 pin)
- Risk 4 pinned decision: **retire** the gate (M1-004 knowledge #5 anticipated
  replacing the derivation when the director lands; the script lands first
  here). Sim-side completion now owns reward → advance; Game-side derived
  schedule is dead weight.
- Failing test: delete `tests/Bloomfall.Game.Tests/WaveRewardGateTests.cs`
  together with the gate (its pins — IsComplete at tick 309, ParseWave1Schedule
  — are superseded by `WaveScriptTests` + `WaveOneLoopTests` sim-side pins).
  No new xunit test: Boot is Node2D (crashes headless xunit, AGENTS.md); its
  behavior is covered by the sim suite + the Cycle 10 manual gate.
- Minimal implementation:
  - Delete `src/Bloomfall.Game/WaveRewardGate.cs` +
    `tests/Bloomfall.Game.Tests/WaveRewardGateTests.cs`.
  - `src/Bloomfall.Game/Scenes/Boot.cs` — `_Ready` keeps Phase=Combat /
    `State.Wave = 1` setup (Run wires the script; wave 1 activates at tick 0),
    drops `WaveRewardGate.ParseWave1Schedule` + `_wave1LastDueTick` /
    `_wave1EverSpawned` / `_wave1RewardGranted` fields (Boot.cs:28–33, 67–92);
    `_Process` (Boot.cs:110–121) watches `State.Wave` changes instead of the
    IsComplete gate (wave-advance log/hint), no reward granting in the view.
  - `src/Bloomfall.Game/Ui/Hud.cs` — already displays `State.Wave` honestly
    (Hud.cs:57); update the stale "0 until M3-002" comment.
- Verify: `dotnet build BLOOMFALL.sln` green;
  `dotnet test tests/Bloomfall.Sim.Tests` green;
  `dotnet test tests/Bloomfall.Game.Tests` green (gate tests gone with the gate).

### Cycle 10: Manual AC 10 gate (build, suites, Godot smoke, GUI checklist)
- Commands (exact):
  1. `dotnet build BLOOMFALL.sln`
  2. `dotnet test tests/Bloomfall.Sim.Tests`
  3. `dotnet test tests/Bloomfall.Game.Tests`
  4. `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .`
     — boot, `_Draw`, sim progress execute; kill after a few seconds; no
     SCRIPT ERROR in output; waves progress past 1 as the script advances.
  5. GUI run with the standing stale-assembly checklist (AGENTS.md AC 3):
     `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` →
     restart the Godot editor (or Build → Reload Current Project) → run —
     watch waves 1→4 in the HUD, the corruptor rot trail on the east lane, and
     the bloom beat firing whenever fertility crosses 0.6 (empirical crossing
     wave is QA observation, Risk 2).
- Expected: all green; no data/sim changes expected here — any failure routes
  back to the owning cycle.

## Branch

`sdlc/M2-003-corruptor-rot-wave-four`

## Out of scope for this task

- Full `WaveDirector`, 12-wave table, inter-wave pacing, pressure-wave scaling,
  soft-lock guard — M3-002 (waves 5–11 data stays placeholder).
- Phase state machine (Scouting/Tending/Victory) — M3-001; waves run Combat-only
  (Boot sets `Phase = Combat`).
- Husk armor reduction in `DamagePipeline` — M3-004 (husk is a 90 HP sponge
  here); Ash Moth/Burrower/Spore Thief stats — M3-004.
- Spit seed-pool unlock — M4-002. Dreams after wave 2 — M3-005. Feral
  mutations, toxic-soil Feral outcome, nightmare guard — M5-001/M5-003.
  Heartwood regen — unscheduled.
- Sickle-clears-corruptor-rot-for-compost variants beyond AC 3; Maw behavior
  unchanged (eats all rot 12 × 1.5 regardless of source).
- View/sprite work (corruptor/husk sprites already registered, M1-004 knowledge
  #3/#6 — guarded load, no view changes needed).

## Risks / fallbacks

1. **Wave-2 split-pair reading** (pinned, story-plan Risk 1): 10 cinderlings =
   6 singles vent_north dues 0–150 + 2 pairs at dues 180/210 (one N + one E
   each, same tick). If Appendix B intended 8 total, retune is data-only
   (`vent_groups` counts/dues).
2. **Bloom may cross 0.6 before wave 4** (Risk 2): banking decay piles
   (+4%/pile) can cross during waves 2–3 (wave 1's 6 kills alone reach
   20%+24% = 44%). Mechanics pinned by Cycle 4 threshold tests; the empirical
   crossing wave is QA observation (Cycle 10 step 5), not a sim assertion.
   Harvesting moderates it exactly as intended.
3. **Corruptor rot trail is heavy** (Risk 3): ~11 tiles per corruptor on the
   ~11-tile east lane (3 corruptors ≈ 33 tiles of a 24×16 map). If QA finds it
   swamps the map, a poison-interval constant (poison every N ticks) is the
   data-only tuning knob — no code reshape.
4. **WaveRewardGate fate** (Risk 4): pinned **retire** in Cycle 9;
   `WaveRewardGateTests` deleted with the gate, sim-side pins supersede.
5. **`Sim.Spawns` removal is a breaking API change** (Risk 5): all six
   call-site updates pinned in Cycle 6 (EnemyMarchTests:107/237 build a
   one-wave script; five `Spawns = null` sites become `Script = null`). Wave-1
   empirical pins survive via the updated WaveOneLoopTests pins.
6. **EconomyConfig fail-fast pins** (Risk 6): `rot_bloom_threshold` validated
   after the starting-state keys; five EconomyTests fixtures gain the key
   (Cycle 4 list) so their intended rule ids still fire; RunDataRootTests
   carries no fertility fixture (golden copy) — verify in Cycle 6.
7. **Bloomed rot payout** (Risk 7, resolved): bloomed (fertility-driven) rot is
   source corpse → sickle-clearable for 12 Compost (GDD §7.1 line 149). Only
   corruptor-source rot pays 0.
8. **Stale-assembly GUI verdicts** (AGENTS.md standing item): Cycle 10 step 5
   runs the SyncData → build → editor-restart checklist before any GUI verdict.