---
story-key: M3a-004-soloist-minimal-boss
step: 3
subject: PROGRESS/stories/M3a-004-soloist-minimal-boss/story.md + PROGRESS/stories/M3a-004-soloist-minimal-boss/story-plan.md + PROGRESS/stories/M3a-004-soloist-minimal-boss/story-evaluation.md
subject-revision: af365c7 + bcabd9a6 + 5f0bb18b + 12007194
produced-at: 2026-12-24 22:07
---

# Implementation Plan: M3a-004-soloist-minimal-boss

**Cycle count: 5** (Cycles 1–4 TDD + Cycle 5 finish). ≥ 4 cycles → step 5 runs
in **split-orchestrator mode** (RED/GREEN workers per cycle).

**Verified repo facts this plan builds on** (re-verified at step 3):

- `MovementFor` (Sim.cs L92–97) has no `"boss"` case; `BossMovement`
  (MovementArchetypes.cs L72–76) throws `NotSupportedException`. `FlyingMovement`
  is the axis-rule math to copy (larger |delta| first, X wins ties, delta-zero
  returns current tile).
- `Targeting.SelectTarget` (Combat/Targeting.cs L45) eligibility is
  `Movement == "ground"` OR (`"flying"` && hitsAir) — a soloist with
  `Movement == "boss"` becomes **untargetable** unless "boss" is added. The
  kill path (AC 9) requires it: ground organs must be able to shoot the boss.
- `EnemyStats` is a positional record with trailing optionals from position 4
  (Enemy.cs L87–89); 23 inline `new EnemyStats(` constructions in the test
  suite stay source-compatible with additive trailing optionals.
- `data/enemies.json` soloist already carries `"boss": true` (unconsumed);
  `movement` flips `"ground"` → `"boss"`; `death_compost`/`corpse_members` are
  new keys. Wave-12 table (heartwood.json L77–83): soloist vent_north due 0 +
  2×8 cinderlings vent_east dues 300/540. `data/organs.json`: only Thorn has
  `dmg`/`rate` (12 × 1.0 = 12 DPS) + `rng: 4` + `projectile_speed: 10`.
- `RunModifiers` members are **static** (Waves/RunModifiers.cs); `RunState.
  Modifiers` is the read handle. DreamTests pattern: set statics directly,
  reset to D4 defaults before/after (statics leak in-process). Defaults:
  `SoloistStartHpFraction` 0, `SoloistRewriteCount` 3, `EnragedSoloist` false.
- Step order in `Sim.Step()`: (2) spawn block → (3) movement → `CombatStep()`
  → corpse decay → (5) leak → 5b wave terminality. `CombatStep` internal order:
  (a) cooldown/fire → (b) projectile travel/hit → (c) pile aging → (d) Id-order
  death sweep (`RecordCorpseDeath` + `ResolveDrops`). Threshold slot pins
  between (b) and (c)/(d) — same-tick spawn means the 100% threshold fires on
  the spawn tick (AC 3).
- `RecordCorpseDeath` (Sim.cs L1409) records a **solo** pile (Members 1) and
  merges only piles within Chebyshev ≤ 1; a lone soloist death yields
  Members 1 → the giant pile must be seeded directly at `corpse_members: 3`
  (evaluator note 1).
- Checkpoint serializes `RunState` wholesale (`JsonSerializer.Serialize(run.
  Sim.State)`); `Capture_ProducesVersionedEnvelope` pins 19 properties by
  presence (current RunState has 22 — M3-005 added 3 without churn). New
  `Enemy`/`Projectile` fields ride `RunState.Enemies`/`Projectiles` wholesale;
  **no new RunState property, no new RNG stream** (five named streams: drops,
  wild-graft, rot-feed, nightmare-target, contagion — no `soloist-copy`).
- `WaveScriptTests` pins wave-12 arm at tick 7553, soloist spawn 7554, escort
  squads 7853–8063 / 8093–8303, Victory terminal at 8522 (leak-only).
- No `src/Bloomfall.Game/` or `tests/Bloomfall.Game.Tests/` soloist references;
  the view has no movement-string dispatch (brief-verified). No Game code
  expected; Godot smoke gate still runs (data + sim change).

## Pinned design decisions (from steps 1–2 + step-3 verification)

1. **BossMovement** = `FlyingMovement` math verbatim (axis-rule beeline toward
   the Heartwood, ignores Blocked and the flow field entirely) — ARCHITECTURE
   §3.3 "ignores branches entirely"; soft-lock impossible.
2. **Targeting**: `"boss"` movement is always eligible (ground-equivalent) —
   one-line change in `SelectTarget`; burrower stays ineligible (existing pin
   untouched). Without it the movement flip makes the boss unkillable by
   organ projectiles.
3. **EnemyStats trailing optionals** (order after `SecondarySample`):
   `bool IsBoss = false, int DeathCompost = 0, int CorpseMembers = 0`. Loader:
   `boss` bool default-false (same pattern as `soil_poison`); `death_compost`
   and `corpse_members` ints with the armor fail-fast pattern (present-but-
   non-integer → `MapLoadException`).
4. **Enemy boss fields** (serializable, ride `RunState.Enemies`):
   `bool IsBoss`, `string? CopiedOrganId` (null until first copy),
   `int RewritesFired` (thresholds fired so far; descending threshold order
   makes the counter the fired-set).
5. **Copy projectile**: reuse the existing pool. Add `Vec2i TargetOrganTile`
   to `Projectile`; a copy shot carries `TargetEnemyId = 0` (safe sentinel —
   enemy Ids start at 1) and arrives when `Travelled ≥ Chebyshev(OriginTile,
   TargetOrganTile)`; on arrival it **fizzles** (no damage — organisms have no
   HP, GDD C.1; mechanical bite is M6-001/M7). No organisms at fire time →
   `TargetOrganTile = soloist tile` (distance 0 → arrives next tick, fizzles)
   — "copy recorded, projectile fizzles" with zero extra branching.
6. **Thresholds — integer math only** (float trap: `0.3 × 300 = 89.99…`):
   - Standard (`SoloistStartHpFraction == 0` → read as 1.0, documented in
     code per Risk 7; `SoloistRewriteCount == 3`): GDD Appendix B 100/60/20%
     as integer ratios of base max HP: `{maxHp, maxHp * 3 / 5, maxHp / 5}`
     = {300, 180, 60}. (Count ≠ 3 standard fallback: evenly spaced from 1.0 —
     unreachable with current data, documented.)
   - Enraged (`SoloistStartHpFraction > 0`): `startHp = (int)(fraction ×
     maxHp + 1e-9)` (0.4 → 120, epsilon absorbs binary drift, combat-step
     precedent); `step = startHp / count` integer division (120/4 = 30);
     thresholds `startHp − i × step`, i = 0..count−1 = {120, 90, 60, 30}.
   - Fire loop per boss enemy: `i = RewritesFired; while (i < count &&
     Hp ≤ thresholds[i]) { fire rewrite i; i++; }` — burst crossing (200→50)
     fires every crossed threshold exactly once; each fire re-scans the
     highest-DPS organ (mid-fight adaptation, A.9).
7. **Highest-DPS scan** (A.9): scan `State.Organisms` in list order ×
   `OrganSlots` in slot order; DPS = `(organ.Dmg ?? 0) × (organ.Rate ?? 0)`
   (double multiply — deterministic, no transcendentals); strict `>` keeps
   the first on ties → all-zero case falls to the first slotted organ (story
   plan Risk 3, accepted). No organisms → null.
8. **Nearest organism**: minimum Chebyshev distance from the soloist's tile,
   strict `<` → first in list order on ties.
9. **Copy projectile stats**: `Dmg = organ.Dmg ?? 0` (raw — no fertility band
   scaling; the boss copy is not a planted organism), `Speed = organ.Projectile
   Speed ?? 0` (Thorn = 10; a speedless organ's shot never arrives — documented,
   only Thorn has DPS today).
10. **Death payout** (Id-order sweep, per dead enemy): look up `EnemyStats`;
    `DeathCompost > 0` → `State.Compost.Grant(DeathCompost)` (soloist +60);
    `CorpseMembers ≥ 3` → seed the pile **directly**
    `new CorpsePile { Tile, Members = CorpseMembers, AgeSeconds = 0 }` (formed
    per the existing ≥ 3 rule, no young-merge ambiguity — evaluator note 1);
    otherwise `RecordCorpseDeath(tile)` unchanged (zero regression for the
    other six enemy types).
11. **Victory**: existing step-5b terminality (wave 12 absent from
    `WaveSapRewards` → `GrantWaveReward` no-op, `HasWave(13)` false → Victory)
    — pin only, no code.
12. **Spawn hook**: spawn block copies `stats.IsBoss` onto `Enemy.IsBoss`;
    for bosses with `State.Modifiers.SoloistStartHpFraction > 0`, spawn Hp =
    `Soloist.StartHp(stats.Hp, modifiers)` (120 Enraged / 300 standard).
13. **M2-001 decay**: the giant pile gets the existing 45 s decay grant
    (+8 Compost / +4% Fertility, one-shot latch) — existing machinery, no
    double-count with the immediate 60 Compost (evaluator note 2).
14. **RunModifiers access**: read via `State.Modifiers` (static-backed);
    `SoloistTests` sets the statics directly with try/finally reset to D4
    defaults (DreamTests pattern — statics leak in-process; xunit class-level
    parallelism accepted, same exposure DreamTests already lives with).

## Criterion → test map

| AC | Test(s) (file `tests/Bloomfall.Sim.Tests/SoloistTests.cs` unless noted) | Cycle |
|----|------|-------|
| 1 spawn + boss movement | `BossMovement_BeelinesAxisRule_XWinsTies`; `Soloist_SpawnsDueZero_MarchesSealedLaneToHeartwood`; regression: `WaveScriptTests` (8522 pin), `EnemyBehaviorTests` | 1 |
| 2 knockback-immunity flag | `Soloist_GoldenData_BossFlagsPinned` (soloist IsBoss true, DeathCompost 60, CorpseMembers 3; all other six MVP enemies false/0/0); serializable pin via Cycle 4 checkpoint test | 1, 4 |
| 3 copy thresholds order-independent | `Thresholds_Standard_FireOnceAt300_180_60`; `Thresholds_BurstCross_200to50_FiresCrossedThresholdsOnce` | 2 |
| 4 highest-DPS organ copy (A.9) | `HighestDps_ThornWins_StatlessTiesScanOrder` | 2 |
| 5 copy fires | `Rewrite_FiresThornProjectileAtNearestOrganism`; `Rewrite_NearestTie_FirstInListOrder`; `Rewrite_NoOrganisms_ProjectileFizzlesOnArrival` | 2 |
| 6 RunModifiers variants | `Thresholds_Standard_FireOnceAt300_180_60` (fraction 0 → 300 HP); `Thresholds_Enraged_Spawn120_Thresholds120_90_60_30_FourRewrites` | 2 |
| 7 escort squads per wave table | `Wave12_EscortSquads_DuesCountsAndStatsPin`; regression: `WaveScriptTests` spawn log, `WaveDataTests` L204 group pin | 4 |
| 8 death payout → giant pile → 60 Compost | `SoloistDeath_Pays60Compost_GiantPileMembers3`; regression: `NonBossDeath_SoloPileUnchanged_NoCompost` | 3 |
| 9 Victory path | `Wave12_SoloistAndEscortsDead_LandsVictory_NoSapReward`; regression: `WaveScriptTests` Victory terminality | 3 |
| 10 determinism + serializability | `SoloistFight_DrawsNoRng_StreamPositionsUnchanged`; `Determinism_TwoSoloistRuns_IdenticalStateHash`; `MidFightCheckpoint_BossState_RoundTripsBitIdentical` | 4 |

## TDD cycles

### Cycle 1: Boss movement, dispatch, targeting, data flip, boss flags (AC 1, 2)

- **Failing tests** (`tests/Bloomfall.Sim.Tests/SoloistTests.cs`, new file —
  header mirrors EnemyBehaviorTests: golden-map fixture helpers,
  `SealedGoldenGrid()` sealing columns 11–13 / rows 0–7, Heartwood [12,8],
  vent_north [12,0]):
  - `BossMovement_BeelinesAxisRule_XWinsTies` — unit pins on `BossMovement.
    NextTile`: (0,0)→goal (10,4) steps +X (|Δx| ≥ |Δy|); (0,5)→goal (4,0)
    steps +Y; delta-zero returns the current tile; on the sealed grid it
    returns the beeline tile regardless of Blocked.
  - `Soloist_SpawnsDueZero_MarchesSealedLaneToHeartwood` — inline wave script
    (soloist due 0, vent [12,0]) on `SealedGoldenGrid()`: soloist spawns tick 1
    (wave-active + 1), marches 8 tiles straight to Heartwood [12,8] (1.0 t/s),
    leaks for 25 SapLevel — never frozen, never soft-locked.
  - `Soloist_GoldenData_BossFlagsPinned` — `new Run(seed: 1234)` golden data:
    `stats["soloist"] == new EnemyStats(300, 25, 1.0f, "boss", false, 0, false,
    "", "", true, 60, 3)`; every other MVP enemy (cinderling, husk, ash_moth,
    burrower, corruptor, spore_thief) `IsBoss == false`, `DeathCompost == 0`,
    `CorpseMembers == 0`.
  - `BossMovement_TargetedByGroundOrgans` — Thorn organism at [12,7] (range 4),
    soloist marching at [12,4]: `Targeting.SelectTarget` picks the soloist
    (`Movement == "boss"` eligible, ground-equivalent).
- **Minimal implementation**:
  - `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs` — `BossMovement.NextTile`
    = FlyingMovement math (axis rule, X wins ties, delta-zero current tile);
    doc comment cites ARCHITECTURE §3.3 + Appendix B arena rule.
  - `src/Bloomfall.Sim/Core/Sim.cs` — add `private static readonly
    BossMovement BossArchetype = new();` + `"boss" => BossArchetype` case in
    `MovementFor` (L92–97).
  - `src/Bloomfall.Sim/Entities/Enemy.cs` — `Enemy.IsBoss` (bool, serializable,
    doc: future KnockedBack immunity contract); `EnemyStats` trailing optionals
    `bool IsBoss = false, int DeathCompost = 0, int CorpseMembers = 0` (M3a-004
    doc comment line).
  - `src/Bloomfall.Sim/Run.cs` (~L106 loader) — `boss` bool (default false,
    `soil_poison` pattern); `death_compost` / `corpse_members` ints with the
    armor fail-fast (`enemy_death_compost_invalid` / `enemy_corpse_members_
    invalid`); pass into `EnemyStats` ctor.
  - `src/Bloomfall.Sim/Combat/Targeting.cs` — eligibility line:
    `Movement == "boss"` always eligible (doc: boss = ground-walker, Appendix B).
  - `data/enemies.json` — soloist entry: `"movement": "boss"` (was "ground"),
    add `"death_compost": 60`, `"corpse_members": 3` (`boss: true` already
    present); `$comment_m3a_004_tuning` line documenting the pins.
- **Data changes**: `data/enemies.json` soloist entry as above.
- **Churn (same commit)**: `tests/Bloomfall.Sim.Tests/EnemyStatsDataTests.cs`
  L84 + L119 soloist pins → `new EnemyStats(300, 25, 1.0f, "boss", false, 0,
  false, "", "", true, 60, 3)`; comment "plain stat-block until M6" updated.
- **Verify**: `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~SoloistTests` → RED (BossMovement throws
  NotSupportedException; flags absent) → GREEN after impl; then
  `dotnet test tests/Bloomfall.Sim.Tests` full suite green (EnemyStatsDataTests
  churn included; WaveScriptTests 8522 pin must hold — beeline down the same
  north lane = identical march duration).

### Cycle 2: Thresholds, start fraction, highest-DPS scan, copy projectile (AC 3, 4, 5, 6)

- **Failing tests** (`SoloistTests.cs`):
  - `Thresholds_Standard_FireOnceAt300_180_60` — default modifiers (fraction
    0, count 3, reset in try/finally): soloist spawns at 300 HP; threshold t0
    (300) fires on the spawn tick (spawn step runs before CombatStep in the
    same `Step`); `RewritesFired == 1`, `CopiedOrganId` set; damage to ≤ 180
    fires t1; ≤ 60 fires t2; further ticks at Hp ≤ 60 add no fires (exactly
    once each); a third burst below 60 still caps at 3.
  - `Thresholds_BurstCross_200to50_FiresCrossedThresholdsOnce` — one damage
    burst 200 → 50 crosses 180 and 60: both fire exactly once
    (`RewritesFired` goes 1 → 3), no order dependence.
  - `Thresholds_Enraged_Spawn120_Thresholds120_90_60_30_FourRewrites` — set
    statics `SoloistStartHpFraction = 0.4`, `SoloistRewriteCount = 4`,
    `EnragedSoloist = true` (try/finally reset): spawn Hp == 120
    (`floor(0.4 × 300)`); thresholds pin {120, 90, 60, 30} exactly (integer
    math — catches the `0.3 × 300 = 89.99…` float trap); four rewrites fire
    at 120 (spawn)/90/60/30.
  - `HighestDps_ThornWins_StatlessTiesScanOrder` — unit on
    `Soloist.HighestDpsOrganId`: slots [thorn, lash] → "thorn" (12 × 1.0 beats
    0); slots [spit, hum] (all statless → DPS 0) → "spit" (first slot, scan
    order); organisms [lash], [thorn] → "thorn" (cross-organism scan); no
    organisms → null.
  - `Rewrite_FiresThornProjectileAtNearestOrganism` — Mature Thorn organism at
    [12,6], soloist at [12,4], force a threshold crossing (damage past a
    threshold): `State.Projectiles` gains one projectile with `Dmg == 12`
    (Thorn data dmg), `Speed == 10` (projectile_speed), `OriginTile == [12,4]`
    (soloist tile), `TargetOrganTile == [12,6]`, `TargetEnemyId == 0`.
  - `Rewrite_NearestTie_FirstInListOrder` — two organisms equidistant (Chebyshev)
    from the soloist: `TargetOrganTile` = the first in `State.Organisms` order.
  - `Rewrite_NoOrganisms_ProjectileFizzlesOnArrival` — no organisms: the
    rewrite still fires (`RewritesFired` 1, `CopiedOrganId` null), a projectile
    exists with `TargetOrganTile == soloist tile` (distance 0); on the next
    combat tick it arrives and is removed (fizzle — no damage anywhere, no
    corpse pile).
- **Minimal implementation**:
  - `src/Bloomfall.Sim/Boss/Soloist.cs` (new — dir exists, empty): static pure
    helpers — `StartHp(int maxHp, RunModifiers mods)` (fraction > 0 →
    `(int)(fraction × maxHp + 1e-9)`, else maxHp; Risk-7 reading documented in
    code); `ThresholdHpPoints(int maxHp, RunModifiers mods)` (pinned decision
    6 integer math); `HighestDpsOrganId(IReadOnlyList<Organism>, OrganCatalog)`
    (scan order, strict `>`); `NearestOrganismTile(Vec2i from,
    IReadOnlyList<Organism>)` (min Chebyshev, strict `<`); rewrite fire loop
    (`i = RewritesFired; while i < count && Hp ≤ thresholds[i]`). Zero RNG, no
    transcendentals (§3.14).
  - `src/Bloomfall.Sim/Entities/Enemy.cs` — `CopiedOrganId` (string?, null) +
    `RewritesFired` (int) serializable fields.
  - `src/Bloomfall.Sim/Entities/Projectile.cs` — `TargetOrganTile` (Vec2i) +
    doc: copy shot sentinel `TargetEnemyId == 0`, fizzle on arrival (no
    organism HP, GDD C.1; bite M6-001/M7).
  - `src/Bloomfall.Sim/Core/Sim.cs` — spawn block (~L985): `IsBoss =
    stats.IsBoss`; boss + `SoloistStartHpFraction > 0` → `Hp =
    Soloist.StartHp(stats.Hp, State.Modifiers)`. `CombatStep`: new slot (b2)
    between projectile travel/hit and pile aging/death sweep — per `IsBoss`
    enemy in `State.Enemies`: fire crossed thresholds, set `CopiedOrganId`
    (re-scan each fire), fire the copy projectile through `_projectilePool`
    (same pool/`_nextProjectileId` pattern as `FireProjectile`; new private
    `FireSoloistCopy(Vec2i originTile, OrganDef organ, Vec2i organTile)`).
    Travel step (b): `TargetEnemyId == 0` shots arrive on
    `Travelled ≥ Chebyshev(OriginTile, TargetOrganTile)` and fizzle on arrival.
- **Data changes**: none (thresholds derive from RunModifiers + base max HP;
  the 100/60/20 and every-10% readings are GDD Appendix B spec, not tunables).
- **Verify**: `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~SoloistTests` → RED (Soloist.cs absent, fields absent) →
  GREEN; `dotnet test tests/Bloomfall.Sim.Tests` full suite green.

### Cycle 3: Death payout, giant pile, Victory (AC 8, AC 9)

- **Failing tests** (`SoloistTests.cs`):
  - `SoloistDeath_Pays60Compost_GiantPileMembers3` — golden `Run(seed: 1234)`
    (real enemies.json/waves data), arm wave 12 (`State.Wave = 12`,
    `WaveActiveSinceTick = Tick`, `BeginWave()`), advance 1 tick (soloist
    spawns at vent_north [12,0]), zero its Hp, advance the death sweep:
    `State.Compost.Amount` increased by exactly 60; `State.CorpsePiles`
    contains a pile at the death tile with `Members == 3` (seeded at
    `corpse_members`, not a Members-1 solo) and `AgeSeconds == 0`.
  - `NonBossDeath_SoloPileUnchanged_NoCompost` — regression pin: a cinderling
    death still records a Members-1 solo pile via `RecordCorpseDeath` and pays
    no death compost (existing machinery untouched for the other six types).
  - `Wave12_SoloistAndEscortsDead_LandsVictory_NoSapReward` — golden Run, wave
    12 armed: kill the soloist and all 16 escorts (Hp → 0, death sweep), advance
    until queues exhaust: `State.Phase == RunPhase.Victory`; `State.Sap.Amount`
    unchanged (wave 12 absent from `WaveSapRewards` — `GrantWaveReward` no-op);
    `LastRewardedWave == 12`.
- **Minimal implementation**:
  - `src/Bloomfall.Sim/Core/Sim.cs` — Id-order death sweep (L1336–1350): look
    up `EnemyStats` per dead enemy; `DeathCompost > 0` → `State.Compost.Grant`
    (before `ResolveDrops`, same sweep); `CorpseMembers ≥ 3` → seed the pile
    directly `new CorpsePile { Tile = enemy.Tile, Members = stats.CorpseMembers,
    AgeSeconds = 0 }` (evaluator note 1 — bypasses the Members-1 solo record);
    else `RecordCorpseDeath(enemy.Tile)` unchanged. Victory path: existing
    step-5b, pin only — no code.
- **Data changes**: none (`death_compost: 60` / `corpse_members: 3` landed in
  Cycle 1).
- **Verify**: `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~SoloistTests` → RED (payout absent) → GREEN; full suite
  green — `CorpsePileTests`, `CorpseDecayTests`, `DropTests` untouched;
  `WaveScriptTests` 8522 Victory pin still green.

### Cycle 4: Determinism, checkpoint round-trip, escort pin (AC 7, 10)

- **Failing tests** (`SoloistTests.cs`):
  - `SoloistFight_DrawsNoRng_StreamPositionsUnchanged` — capture
    `sim.Rng.GetState()` + all five `RngStreams` states (iterate
    `RngStreams.StreamNames`) before a full soloist fight (wave-12 arm → spawn
    → 3 threshold rewrites with a Thorn organism planted → death → payout);
    after: all six positions bit-identical (copy is pure arithmetic + table
    lookup; no `soloist-copy` stream, zero draws).
  - `Determinism_TwoSoloistRuns_IdenticalStateHash` — two golden Runs, same
    seed, identical wave-12 fight script (same kills/ticks):
    `RunCheckpoint.Hash(RunCheckpoint.CaptureJson(run))` equal for both
    (DeterminismTests pattern).
  - `MidFightCheckpoint_BossState_RoundTripsBitIdentical` — mid-fight capture
    (soloist alive with `CopiedOrganId` set + `RewritesFired ≥ 1` + an in-flight
    organ-shot projectile): `RunCheckpoint.Capture` → `Restore` into a fresh
    Run; assert `JsonSerializer.Serialize(State)` bit-identical and dual-run
    continuation identical (mirrors
    `CheckpointTests.MidCombatRestore_ProjectilesInFlight_DualRunIdentical`).
    Boss fields ride `RunState.Enemies` wholesale — no RunState property added,
    `Capture_ProducesVersionedEnvelope` 19-property pin untouched.
  - `Wave12_EscortSquads_DuesCountsAndStatsPin` — golden wave-12 harness (arm
    at tick T, `WaveActiveSinceTick = T`): soloist spawns tick T+1 (due 0,
    movement "boss", 300/25/1.0); exactly 16 cinderlings spawn in two squads
    of 8 at dues 300 and 540 relative to T (spawn ticks T+300…T+510 and
    T+540…T+750 — WaveScriptTests convention: 7853–8063 / 8093–8303 when armed
    at 7553); every escort carries cinderling stats (20 HP, leak 2, 3.0 t/s,
    ground). Table data unchanged — pin only.
- **Minimal implementation**: none expected — pin cycle over existing
  machinery (RngStreams positions, RunCheckpoint, spawn block). If any pin
  fails (e.g. `WaveScriptTests` TerminalTick 8522 shifts because boss beeline
  changes soloist march duration), fix the discrepancy in this cycle and
  document why.
- **Data changes**: none.
- **Verify**: `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~SoloistTests` → GREEN (pins; any RED here is a Cycle 2/3
  defect to fix); full suite green including `CheckpointTests`,
  `DeterminismTests`, `WaveScriptTests`, `DreamTests` (RunModifiers statics
  reset discipline holds across parallel classes).

### Cycle 5 (finish): full verification + Godot smoke gate

- `dotnet run --project tools/SyncData` (data → `src/Bloomfall.Game/res/data`).
- `dotnet build BLOOMFALL.sln`.
- `dotnet test tests/Bloomfall.Sim.Tests` (full — all cycles' tests + every
  regression pin).
- `dotnet test tests/Bloomfall.Game.Tests`.
- Godot headless smoke gate (data + sim change):
  `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot
  --headless .` — boot, `_Draw`, sim progress execute; kill after a few
  seconds. (GUI runs, if needed, require the stale-assembly checklist:
  SyncData → build → editor restart/reload → run.)
- Compose `impl-report.md` (verification results, cycle log, deviations).

## Branch

`sdlc/M3a-004-soloist-minimal-boss` (orchestrator owns branch setup; no
commits by planning steps).

## Out of scope for this task

- Wave-10 echoes (weak copies), C.6 Feral-archetype organ preference,
  persistent `PlayerHighestDpsOrgan` / `FeralArchetypeOrgan` RunState tracking
  (M6-001).
- Death organ drops (`sample_rule: "any two table organs the player is
  missing"` — soloist keeps no primary/secondary sample; consumption M6-001).
- Seeds payout (`SoloistSeedPayout` 3/5 — no Seeds wallet in `RunState`;
  M6-001).
- `KnockedBack` status implementation (no `Combat/Statuses.cs` yet — `IsBoss`
  is the contract); boss sprite / gray-organ-on-body copy visual (M3a-005/M6-M7
  juice); first-loss mercy refight (M6).
- Enraged dream-B wiring beyond consuming the existing M3-005 hooks (hooks
  already land via `Sim.ChooseDream`).
- `tools/BalanceExport` §15 CSV (stub, separate story).

## Risks / fallbacks

1. **WaveScriptTests TerminalTick 8522** — the movement flip must not shift the
   soloist's march duration (leak-only harness). Beeline down the same north
   lane at 1.0 t/s = identical tile transitions; expect green. If 8522 shifts,
   Cycle 4 investigates and re-pins with justification.
2. **EnemyStats positional-record churn** — additive trailing optionals only
   (23 inline constructions stay source-compatible); `EnemyStatsDataTests`
   L84/L119 pins churn in the same commit as the data flip (evaluator note 3).
3. **RunModifiers statics leak in-process** — SoloistTests sets statics with
   try/finally reset to D4 defaults (DreamTests pattern). xunit class-level
   parallelism gives a small race window DreamTests already tolerates; if
   flake appears, gate both classes into one xunit collection.
4. **Threshold float traps** — `0.6 × 300 = 179.99…`, `0.3 × 300 = 89.99…`:
   integer ratios (`maxHp * 3 / 5`, `maxHp / 5`) + epsilon `1e-9` on the
   fraction multiply; integer division for the Enraged step. Cycle 2 pins
   {120, 90, 60, 30} exactly.
5. **Checkpoint envelope** — no new RunState property, no new RNG stream: the
   19-property presence pin and the six-RNG-position envelope stay untouched;
   new `Enemy`/`Projectile` fields serialize wholesale. `Restore_MutatesEvery
   Field` enumerates the 19 RunState properties — no churn expected.
6. **Targeting "boss" eligibility** — required for the kill path; regression:
   burrower stays ineligible (existing CombatTests/EnemyBehaviorTests pins
   untouched), flying still requires hits_air.
7. **Speedless copy organ** — a copied organ without `projectile_speed` gets
   `Speed = 0` and its shot never arrives (stays in `State.Projectiles`).
   Unreachable today (only Thorn has dmg/rate and Thorn has speed 10);
   documented for M6-001.
8. **All-zero DPS** — pinned: tie-break scan order → first slotted organ
   (story-plan Risk 3, accepted in evaluation). Never empty, never RNG.
9. **M2-001 decay on the giant pile** — the existing 45 s decay grant applies
   on top of the immediate 60 Compost; do not double-count or latch over it
   (evaluator note 2). `CorpseDecayTests` must stay green.
10. **Test filters** — use `FullyQualifiedName~SoloistTests` (substring
    over-match hazard, e.g. `~Rng` hits `CombatPath_DrawsNoRng`); Run the
    stale-assembly checklist before any GUI verdict.