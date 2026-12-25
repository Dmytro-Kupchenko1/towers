---
story-key: M3a-004-soloist-minimal-boss
step: 6a
subject: PROGRESS/stories/M3a-004-soloist-minimal-boss/story-plan.md + PROGRESS/stories/M3a-004-soloist-minimal-boss/impl-plan.md + PROGRESS/stories/M3a-004-soloist-minimal-boss/impl-report.md
subject-revision: af365c7 + 5f0bb18b + 49b5d93f + 557aa407
produced-at: 2026-12-24 23:57
---

# Manual Test Plan: M3a-004-soloist-minimal-boss

## Environment contract

- **Branch:** `sdlc/M3a-004-soloist-minimal-boss`, HEAD `af365c7`. Cycles 1–3
  churn is **uncommitted** on the branch (step 7 owns commits) — step 6b
  verifies the working tree as-is. Confirm with `git branch --show-current` +
  `git rev-parse --short HEAD` before any case.
- **Stale-assembly checklist (before ANY Godot run):**
  `dotnet run --project tools/SyncData` → `dotnet build BLOOMFALL.sln` →
  restart/reload the Godot editor (or Build → Reload Current Project) → run.
  A stale in-memory assembly is the #1 cause of false GUI verdicts.
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot`
  (4.8.stable.mono). Headless: `cd src/Bloomfall.Game && … --headless .`,
  backgrounded, killed after ~6 s (exit 143 = SIGTERM of the healthy engine —
  the expected timeout-kill semantics, not a failure).
- **Seeds / fixtures:** golden seed **1234** (`new Run(seed: 1234)`,
  `dataRoot "data/"` — SoloistTests convention); wave-12 arm at tick T via
  `State.Wave = 12; State.WaveActiveSinceTick = T; BeginWave()`
  (`ArmWave12Golden` pattern); economy trickle zeroed for kill-scripted cases.
- **Harness availability:** BACKLOG-005 (`--qa-script`, `--qa-screenshot`,
  state dump) is **NOT landed** (todo). Current tooling, stated per case:
  - `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~SoloistTests`
    (18 existing tests) and exact-name re-runs of individual tests;
  - throwaway xunit probe tests (QA may add a probe file to
    `tests/Bloomfall.Sim.Tests/` — pure core, no Godot) that script a wave-12
    fight and dump `RunState` JSON + spawn logs to the evidence dir;
  - Godot headless/GUI log greps (boot/tick/error lines).
- **Test-filter hazard:** use `FullyQualifiedName~SoloistTests`; avoid loose
  substrings (`~Rng` over-matches `CombatPath_DrawsNoRng`). Where a case names
  a specific test, run it by exact method name.
- **RunModifiers statics:** `RunModifiers` members are STATIC and leak
  in-process — set with try/finally reset to D4 defaults
  (`SoloistStartHpFraction` 0, `SoloistRewriteCount` 3, `EnragedSoloist` false);
  the `[Collection("RunModifiersStatics")]` gate on SoloistTests + DreamTests
  keeps them sequential.
- **Evidence dir:** `PROGRESS/shared/M3a-004-soloist-minimal-boss/evidence/`,
  files named `TC-NN.<suffix>` (e.g. `TC-01.spawn-log.txt`).

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 7 (+ AC 1 spawn) | headless (scripted probe) | seed 1234, golden data, wave 12 armed at tick T (`WaveActiveSinceTick = T`, `BeginWave()`), trickle zeroed | Throwaway probe (or re-run `Wave12_EscortSquads_DuesCountsAndStatsPin`): drive 970 ticks from T, record every spawn (tick, typeId, tile, Hp) | EXACTLY 17 spawns: soloist at tick T+1, vent_north [12,0], Hp 300 / leak 25 / 1.0 t/s / movement "boss" / IsBoss true; squad 1 = 8 cinderlings at vent_east [23,8], spawn ticks T+300, T+330, …, T+510 (interval 30); squad 2 = 8 cinderlings at ticks T+540, …, T+750; every escort 20 HP / leak 2 / 3.0 t/s / ground / IsBoss false | `TC-01.spawn-log.txt` (tick/type/tile/hp table), `TC-01.state.json` |
| TC-02 | AC 1 (movement) | headless (probe + unit pin) | seed 1234; `SealedGoldenGrid()` fixture (columns 11–13 / rows 0–7 Blocked, Heartwood [12,8], vent_north [12,0]); inline wave script, soloist due 0 | Re-run `Soloist_SpawnsDueZero_MarchesSealedLaneToHeartwood` + `BossMovement_BeelinesAxisRule_XWinsTies`; log tick/tile trace | Soloist spawns tick 1 at [12,0]; marches straight [12,0]→[12,8] at 1.0 t/s (crossings ticks 61/121/…/481, float32 accumulation convention); leaks at tick 481 → SapLevel 100−25 = **75**; tick advances every step (never frozen), tile changes every tick until arrival (never soft-locked). Unit pins: (0,0)→goal (10,4) steps +X (|Δx| ≥ |Δy|); tile (0,5)→goal (4,0) steps −Y (|Δy| 5 > |Δx| 4); tile == goal → returns current tile; sealed grid → beeline tile regardless of Blocked | `TC-02.log` (tick/tile trace + xunit pass lines) |
| TC-03 | AC 2 | headless (data probe) | golden `Run(seed: 1234)`, real `data/` | Re-run `Soloist_GoldenData_BossFlagsPinned`; dump soloist + all MVP enemy stats | Soloist `EnemyStats == (300, 25, 1.0f, "boss", false, 0, false, "", "", true, 60, 3)` (12-arg pin: IsBoss true, DeathCompost 60, CorpseMembers 3); cinderling, husk, ash_moth, burrower, corruptor, spore_thief all `IsBoss == false`, `DeathCompost == 0`, `CorpseMembers == 0`; spawned soloist `Enemy.IsBoss == true` (cross-check TC-01 spawn record) | `TC-03.log` (xunit pass + stat dump) |
| TC-04 | AC 3 | headless (probe) | default modifiers (fraction 0, count 3 — `ResetSoloistModifiers` pattern, try/finally); Mature Thorn planted [12,7] (Chebyshev 7 > rng 4 → no organism shots interfere) | Re-run `Thresholds_Standard_FireOnceAt300_180_60` + `Thresholds_BurstCross_200to50_FiresCrossedThresholdsOnce` | Spawn tick 1 at 300 HP → threshold t0 fires **on the spawn tick** (spawn-before-CombatStep): `RewritesFired == 1`, `CopiedOrganId == "thorn"`; damage to ≤ 180 fires t1; ≤ 60 fires t2; 5 extra ticks at Hp ≤ 60 add **no** fires (cap 3); third burst below 60 still caps at 3. Burst 200→50 in one tick (no tick between) fires both crossed thresholds exactly once: `RewritesFired` 1 → 3, order-independent | `TC-04.log` |
| TC-05 | AC 4 | headless (unit probe) | golden `data/organs.json` catalog (only Thorn has dmg/rate: 12 × 1.0 = 12 DPS) | Re-run `HighestDps_ThornWins_StatlessTiesScanOrder` on `Soloist.HighestDpsOrganId` | Slots [thorn, lash] → `"thorn"` (12 × 1.0 > 0); slots [spit, hum] (all statless → DPS 0) → `"spit"` (first slot; strict `>` tie → scan order); organisms [lash], [thorn] → `"thorn"` (cross-organism scan, list order); no organisms → `null` | `TC-05.log` |
| TC-06 | AC 5 | headless (probe) | boss placed [12,4] at Hp 200 (damage past threshold path); Mature Thorn organism [12,6] | Re-run `Rewrite_FiresThornProjectileAtNearestOrganism`, `Rewrite_NearestTie_FirstInListOrder`, `Rewrite_NoOrganisms_ProjectileFizzlesOnArrival` | (a) exactly one new projectile: `TargetEnemyId == 0` (sentinel), `Dmg == 12` (raw, **not** 15 — no fertility scaling), `Speed == 10.0`, `OriginTile == [12,4]`, `TargetOrganTile == [12,6]`; (b) tie (thorn [12,6] + spit [10,4], both Chebyshev 2 from [12,4]) → `TargetOrganTile == [12,6]` (first in list order), `CopiedOrganId == "thorn"`; (c) no organisms → rewrite still fires (`RewritesFired == 1`, `CopiedOrganId == null`), projectile with `TargetOrganTile == soloist tile` (distance 0) arrives + is removed next tick (fizzle): `Projectiles` empty, Hp unchanged, boss alive, no corpse piles | `TC-06.log` |
| TC-07 | AC 6 | headless (probe, statics set/reset) | statics `SoloistStartHpFraction = 0.4`, `SoloistRewriteCount = 4`, `EnragedSoloist = true` (try/finally reset to D4 defaults); golden wave-12 arm | Re-run `Thresholds_Enraged_Spawn120_Thresholds120_90_60_30_FourRewrites` | Spawn Hp == **120** (`floor(0.4 × 300)`); thresholds pin **exactly {120, 90, 60, 30}** (integer math — Hp exactly 90 must fire t1; catches the `0.3 × 300 = 89.99…` float trap); t0 fires on spawn tick; chain 120→90→60→30 fires t1/t2/t3 → **4 rewrites**; Hp = 10 burst caps at 4. Standard path (fraction 0 → full 300 HP, 3 rewrites) covered by TC-04. Scripted-run reachability: statics are settable in-process (DreamTests/SoloistTests pattern) — the `ChooseDream` seam needs Tending phase + a pending dream, which a direct wave-12 arm does not produce, so the statics route is the scripted path; hooks are read via `State.Modifiers` (no hardcoded dream branch) | `TC-07.log` |
| TC-08 | AC 8 | headless (probe) | golden wave-12 arm (seed 1234): soloist spawns tick 1 at [12,0], 300 HP | Re-run `SoloistDeath_Pays60Compost_GiantPileMembers3` + `NonBossDeath_SoloPileUnchanged_NoCompost`; dump Compost + CorpsePiles before/after | Soloist Hp → 0, tick-2 death sweep: `State.Compost.Amount` delta **exactly +60** (delta pinned, not absolute); exactly one `CorpsePile` at [12,0] with `Members == 3` (direct `corpse_members` seed, **not** a Members-1 solo) and `AgeSeconds == 0`; no sample drops (soloist keeps no primary/secondary sample). Regression: hand-placed cinderling Hp 0 → Members-1 solo pile at death tile via `RecordCorpseDeath`, Compost unchanged (`DeathCompost` 0) | `TC-08.log` + `TC-08.state.json` (compost before/after, pile list) |
| TC-09 | AC 9 | headless (probe) | golden wave-12 arm, trickle zeroed; kill every enemy each tick (Hp → 0 + death sweep) through 800 ticks (last escort due 750 spawns tick 750, dies tick 751) | Re-run `Wave12_SoloistAndEscortsDead_LandsVictory_NoSapReward` | `State.Phase == RunPhase.Victory`; `State.Wave == 12`; `LastRewardedWave == 12`; `State.Sap.Amount` **unchanged** (wave 12 absent from `WaveSapRewards` — no sap reward); `SapLevel == 100` (no leaks) | `TC-09.log` + `TC-09.state.json` (phase/wave/sap/lastRewardedWave) |
| TC-10 | AC 10 | headless (probe ×3) | golden wave-12 arm, seed 1234, Thorn organism planted for the fight | Re-run `SoloistFight_DrawsNoRng_StreamPositionsUnchanged`, `Determinism_TwoSoloistRuns_IdenticalStateHash`, `MidFightCheckpoint_BossState_RoundTripsBitIdentical` | (a) **zero draws:** capture main `Rng.GetState()` + all five named streams (`RngStreams.StreamNames`: drops, wild-graft, rot-feed, nightmare-target, contagion) before/after a full soloist fight (arm → spawn → 3 rewrites → death → payout): all **six** positions bit-identical; no `soloist-copy` stream exists; (b) **dual run:** two golden Runs, identical fight script → `RunCheckpoint.Hash(RunCheckpoint.CaptureJson)` equal AND `JsonSerializer.Serialize(State)` byte-identical; (c) **mid-fight checkpoint:** at tick 1 (soloist [12,0] 300 HP, t0 fired, copy shot [12,0]→[12,6] in flight, `Travelled < Chebyshev 6`): Capture → Restore into a fresh Run → `Serialize(State)` byte-equal at capture point; boss fields (`IsBoss`, `CopiedOrganId`, `RewritesFired == 1`, `Hp == 300`) + projectile (`TargetEnemyId == 0`, `TargetOrganTile`) ride `RunState.Enemies`/`Projectiles` wholesale (no RunState property added — 19-property envelope pin untouched); dual-run continuation 40 ticks past arrival/fizzle (~tick 37): Tick + Serialize + hashes identical | `TC-10.log` + `TC-10.hash.txt` (both run hashes) |
| TC-11 | regression (blast radius) | headless (dotnet test) | clean build: `dotnet build BLOOMFALL.sln` → 0 warnings / 0 errors | `dotnet test tests/Bloomfall.Sim.Tests` **×3 consecutive runs**; `dotnet test tests/Bloomfall.Game.Tests`; `dotnet test tests/Bloomfall.Tool.Tests` | Sim.Tests **302/302** every run (×3 — guards the RunModifiers statics race; pre-gate flake was ~1-in-4 on `DreamTests.RunModifiers_Defaults`); Game.Tests **107/107**; Tool.Tests **57/57**. Named pins that must stay green: `WaveScriptTests` TerminalTick **8522**, `CheckpointTests.Capture_ProducesVersionedEnvelope` (19-property pin unchanged), `CorpsePileTests` / `CorpseDecayTests` / `DropTests`, `EnemyStatsDataTests` 12-arg soloist pins, `DreamTests.RunModifiers_Defaults` | `TC-11.log` (3× summary lines + named-pin results) |
| TC-12 | regression (data changed → smoke gate ACTIVE) | headless (Godot) | stale-assembly checklist first: SyncData → `dotnet build src/Bloomfall.Game` (Debug assembly) | `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .`, backgrounded, killed after ~6 s; grep the log | Clean boot line `Bloomfall boot — run seeded, phase=Combat`; ≥1 `Bloomfall sim tick` line; **zero** grep hits for `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`; kill exit 143 (SIGTERM of the still-running healthy engine = expected timeout-kill semantics) | `TC-12.log` (full Godot log) + `TC-12.grep.txt` (zero-hit check) |
| TC-13 | regression (GUI boot, best-effort) | gui (best-effort) | stale-assembly checklist: SyncData → `dotnet build BLOOMFALL.sln` → **restart/reload the Godot editor** (or Build → Reload Current Project) → run without `--headless` | Launch GUI, let it run ~10 s, capture console + (if a display is available) a window screenshot | Window boots; console shows zero `SCRIPT ERROR` lines; sim ticks progress. No display → record the reason and fall back to TC-12 as the headless equivalent. Note: wave 1 only — the soloist never appears on screen (no wave-skip input; Boot has no Ready input — BACKLOG-005 territory), so this case verifies data-load + `_Draw` health in the real binary only, not boss visuals (deferred to M3a-005/M6–M7) | `TC-13.log` (console), `TC-13.window.png` if capturable |

## Coverage map

| AC | Case(s) | Notes |
|----|---------|-------|
| 1 spawn + boss movement | TC-01 (spawn due/tile/stats), TC-02 (sealed-lane beeline, axis-rule unit pins) | AC split: table spawn in TC-01, movement math in TC-02 |
| 2 knockback-immunity flag | TC-03 (data/flag pins); serializability of `Enemy.IsBoss` via TC-10(c) checkpoint round-trip | `KnockedBack` status doesn't exist — flag is the future contract, pin-only |
| 3 copy thresholds order-independent | TC-04 (fires-once at {300,180,60}, spawn-tick t0, burst-cross, cap 3) | |
| 4 highest-DPS organ copy (A.9) | TC-05 (Thorn wins, statless tie → scan order, cross-organism, empty → null) | |
| 5 copy fires | TC-06 (projectile stats, nearest tie, no-organism fizzle) | |
| 6 RunModifiers variants | TC-07 (Enraged {120,90,60,30} ×4, spawn 120 HP); standard fraction-0 path in TC-04 | Statics route is the scripted-run path (ChooseDream needs Tending + pending dream) |
| 7 escort squads per wave table | TC-01 (17 spawns, dues 300/540, 8+8 cinderling stats) | |
| 8 death payout → giant pile → 60 Compost | TC-08 (+60 delta, Members-3 pile, AgeSeconds 0, no samples; non-boss regression) | |
| 9 Victory path | TC-09 (Victory, Wave 12, no sap reward, SapLevel 100) | |
| 10 determinism + serializability | TC-10 (a: zero draws/six positions; b: dual-run hash; c: mid-fight checkpoint round-trip) | |
| Regression (blast radius) | TC-11 (full suites ×3 + named pins), TC-12 (Godot headless smoke — data/enemies.json changed), TC-13 (GUI boot, best-effort) | Files-changed blast radius: Sim.cs CombatStep/death sweep, Targeting, MovementArchetypes, Enemy/Projectile, Run.cs loader, enemies.json |

All 10 ACs covered. No AC needs GUI-only execution (no "see X" criterion — boss
sprite and gray-organ copy visuals are deferred to M3a-005/M6–M7); GUI appears
only as the best-effort TC-13 boot regression.

**Harness gaps (BACKLOG-005, todo):** no `--qa-script` / state dump exists, so
TC-01/08/09/10 state dumps come from throwaway xunit probes writing JSON to the
evidence dir. When BACKLOG-005 lands, those probes become `--qa-script` state
dumps and TC-13's screenshot becomes `--qa-screenshot`.

## Out of scope

- Boss sprite / gray-organ-on-body copy visual (M3a-005, M6–M7 juice) — nothing
  to verify visually yet.
- Seeds payout (`SoloistSeedPayout` 3/5 — no Seeds wallet in RunState; M6-001).
- `sample_rule` consumption / death organ drops ("any two table organs the player
  is missing" — M6-001).
- `KnockedBack` behavior (status not implemented — no `Combat/Statuses.cs`;
  `IsBoss` flag pin only, TC-03).
- Feral-archetype organ preference (C.6), wave-10 echoes, persistent
  `PlayerHighestDpsOrgan` / `FeralArchetypeOrgan` RunState tracking (M6-001).
- First-loss mercy refight (M6).
- Audio, performance, frame rate.
- `tools/BalanceExport` §15 CSV (stub, separate story).
- GUI reachability of wave 12 (no wave-skip input; Boot has no Ready input —
  BACKLOG-005 territory); the scripted wave-12 runs are sim-core probes.