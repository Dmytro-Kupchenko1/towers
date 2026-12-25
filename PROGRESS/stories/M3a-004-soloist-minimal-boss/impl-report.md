---
story-key: M3a-004-soloist-minimal-boss
step: 5
subject: PROGRESS/stories/M3a-004-soloist-minimal-boss/impl-plan.md
subject-revision: af365c7 + 49b5d93f
produced-at: 2026-12-24 23:50
---

# Implementation Report: M3a-004-soloist-minimal-boss

## Branch

`sdlc/M3a-004-soloist-minimal-boss` (checked out at af365c7; cycles 1–3 churn
uncommitted on the branch — step 7 owns commits).

## Cycles executed

5 of 5 (split-orchestrator mode: RED/GREEN workers per cycle, finish dispatch
for verification + this report). All cycles closed green; orchestrator verified
each RED and GREEN artifact against the worklog.

### Per-cycle RED/GREEN evidence

| Cycle | Scope (ACs) | RED kind + reason | GREEN result | Ping-pongs |
|---|---|---|---|---|
| 1 | Movement/dispatch/targeting/data-flip/flags (1, 2) | compile-red — CS1729: `EnemyStats` has no 12-arg constructor (SoloistTests.cs L61, EnemyStatsDataTests.cs L86/L122); CS1061: no `IsBoss`/`DeathCompost`/`CorpseMembers` (SoloistTests.cs L172–174, L180–182) | SoloistTests 4/4; full Sim.Tests 288/288; build clean; WaveScriptTests 8522 pin holds | 1 — fixture bug in RED-written `BossMovement_BeelinesAxisRule_XWinsTies` (tile never reassigned before asserts 2/3; invisible at compile-red); fixed via two tile reassignments, re-confirmed RED (assertion-red) → GREEN |
| 2 | Thresholds/start-fraction/DPS-scan/copy-projectile (3, 4, 5, 6) | compile-red — CS0234: namespace `Bloomfall.Sim.Boss` does not exist (Soloist.cs absent); code-read confirmed masked errors (no CopiedOrganId/RewritesFired/TargetOrganTile, no spawn hook, no b2 slot) | SoloistTests 11/11; full Sim.Tests 295/295 (+7); build clean | 0 |
| 3 | Death payout/giant pile/Victory (8, 9) | assertion-red — `SoloistDeath_Pays60Compost_GiantPileMembers3` fails at `Assert.Equal(60, compost delta)`: Expected 60, Actual 0 (no DeathCompost payout in death sweep); the two pin tests pass as predicted | SoloistTests 14/14; full Sim.Tests 298/298 (+3); build clean; CorpsePile/CorpseDecay/Drop/WaveScript green | 0 |
| 4 | Determinism/checkpoint/escort pin (7, 10) | green-at-RED (pin cycle, honest record — plan: "Minimal implementation: none expected") — all 4 new tests pass immediately against cycles 1–3 machinery; no artificial failures | Zero production changes; SoloistTests 18/18; Sim.Tests 302/302 ×2 (orchestrator: 8 consecutive clean runs total); Game.Tests 107/107; Tool.Tests 57/57 | 1 — RunModifiers statics race flake (~1-in-4 full-suite runs, `DreamTests.RunModifiers_Defaults` failed) → Risk 3's documented fallback: `[Collection("RunModifiersStatics")]` gate on SoloistTests + DreamTests → 302/302 ×5, zero flakes |

## Files changed

Production (`src/` + `data/`):

- `data/enemies.json` — soloist: `movement` "ground"→"boss", `death_compost: 60`,
  `corpse_members: 3`, `$comment_m3a_004_tuning` (boss: true already present).
- `src/Bloomfall.Sim/Pathing/MovementArchetypes.cs` — `BossMovement.NextTile` =
  FlyingMovement axis-rule beeline math (X wins ties, delta-zero current tile;
  ignores flow field + Blocked).
- `src/Bloomfall.Sim/Core/Sim.cs` — `"boss"` MovementFor dispatch; spawn hook
  (IsBoss copy + Enraged `Soloist.StartHp`); CombatStep b2 threshold slot +
  `FireSoloistCopy`; copy-shot travel/fizzle branch (TargetEnemyId == 0
  sentinel); Id-order death-sweep payout (+60 Compost before ResolveDrops;
  CorpseMembers ≥ 3 → direct-seed Members-3 giant pile).
- `src/Bloomfall.Sim/Entities/Enemy.cs` — `Enemy.IsBoss`/`CopiedOrganId`/
  `RewritesFired` (serializable); `EnemyStats` trailing optionals
  `IsBoss/DeathCompost/CorpseMembers`.
- `src/Bloomfall.Sim/Entities/Projectile.cs` — `TargetOrganTile` + copy-shot
  sentinel/fizzle doc.
- `src/Bloomfall.Sim/Combat/Targeting.cs` — `Movement == "boss"` always
  eligible (ground-equivalent; burrower/flying negatives untouched).
- `src/Bloomfall.Sim/Run.cs` — loader keys `boss`/`death_compost`/
  `corpse_members` with armor-style fail-fast.
- `src/Bloomfall.Sim/Boss/Soloist.cs` (NEW) — pure helpers `StartHp`,
  `ThresholdHpPoints`, `HighestDpsOrganId`, `NearestOrganismTile`. Zero RNG,
  no transcendentals.

Tests (`tests/` — RED workers):

- `tests/Bloomfall.Sim.Tests/SoloistTests.cs` (NEW) — 18 tests across cycles
  1–4 + `[Collection("RunModifiersStatics")]` gate.
- `tests/Bloomfall.Sim.Tests/EnemyStatsDataTests.cs` — soloist pins churned to
  the 12-arg boss block (L86/L122).
- `tests/Bloomfall.Sim.Tests/DreamTests.cs` — `[Collection("RunModifiersStatics")]`
  gate (statics-race flake fix).

## Data changes

`data/enemies.json` only (soloist entry, Cycle 1). SyncData run at finish:
`data/` → `src/Bloomfall.Game/res/data` synced clean. No other data files
touched; wave-12 table, organs.json unchanged (pins only).

## Full verification (Cycle 5, finish)

| Check | Command | Result |
|---|---|---|
| SyncData | `dotnet run --project tools/SyncData` | Synced data/ → src/Bloomfall.Game/res/data |
| Build | `dotnet build BLOOMFALL.sln` | Succeeded, 0 warnings, 0 errors |
| Sim.Tests | `dotnet test tests/Bloomfall.Sim.Tests` | **302/302 passed**, 0 failed (first run, no flake) |
| Game.Tests | `dotnet test tests/Bloomfall.Game.Tests` | **107/107 passed**, 0 failed |
| Tool.Tests | `dotnet test tests/Bloomfall.Tool.Tests` | **57/57 passed**, 0 failed |
| Godot smoke gate | `dotnet build src/Bloomfall.Game` (Debug assembly) then `cd src/Bloomfall.Game && Godot --headless .` (background, killed after 6 s) | **PASS** — clean boot: `Bloomfall boot — run seeded, phase=Combat`; 5× `Bloomfall sim tick` (ticks 60–300); zero hits for `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`; exit 143 (SIGTERM from the manual kill — engine still running healthily, the expected timeout-kill semantics) |

Log: `/private/var/folders/ff/4rmgy2h50x90mhjl10whsrf80000gn/T/opencode/godot-smoke-5.log`.

## Criterion coverage

All 10 ACs covered by SoloistTests.cs's 18 tests + regression pins (plan's
criterion→test map, verified green at finish):

| AC | Test(s) | Cycle |
|----|---------|-------|
| 1 spawn + boss movement | `BossMovement_BeelinesAxisRule_XWinsTies`; `Soloist_SpawnsDueZero_MarchesSealedLaneToHeartwood`; regression: WaveScriptTests (8522 pin), EnemyBehaviorTests | 1 |
| 2 knockback-immunity flag | `Soloist_GoldenData_BossFlagsPinned` (soloist IsBoss true / DeathCompost 60 / CorpseMembers 3; six other MVP enemies false/0/0); serializable pin via Cycle 4 checkpoint test | 1, 4 |
| 3 copy thresholds order-independent | `Thresholds_Standard_FireOnceAt300_180_60`; `Thresholds_BurstCross_200to50_FiresCrossedThresholdsOnce` | 2 |
| 4 highest-DPS organ copy (A.9) | `HighestDps_ThornWins_StatlessTiesScanOrder` | 2 |
| 5 copy fires | `Rewrite_FiresThornProjectileAtNearestOrganism`; `Rewrite_NearestTie_FirstInListOrder`; `Rewrite_NoOrganisms_ProjectileFizzlesOnArrival` | 2 |
| 6 RunModifiers variants | `Thresholds_Standard_FireOnceAt300_180_60` (fraction 0 → 300 HP); `Thresholds_Enraged_Spawn120_Thresholds120_90_60_30_FourRewrites` | 2 |
| 7 escort squads per wave table | `Wave12_EscortSquads_DuesCountsAndStatsPin`; regression: WaveScriptTests spawn log, WaveDataTests L204 group pin | 4 |
| 8 death payout → giant pile → 60 Compost | `SoloistDeath_Pays60Compost_GiantPileMembers3`; regression: `NonBossDeath_SoloPileUnchanged_NoCompost` | 3 |
| 9 Victory path | `Wave12_SoloistAndEscortsDead_LandsVictory_NoSapReward`; regression: WaveScriptTests Victory terminality | 3 |
| 10 determinism + serializability | `SoloistFight_DrawsNoRng_StreamPositionsUnchanged`; `Determinism_TwoSoloistRuns_IdenticalStateHash`; `MidFightCheckpoint_BossState_RoundTripsBitIdentical` | 4 |

## Deviations from plan

a. **Cycle-1 fixture bug fixed via ping-pong** (test-side, no plan change):
   `BossMovement_BeelinesAxisRule_XWinsTies` set `enemy.Tile = (0,0)` once and
   never reassigned, so assert 2 saw delta (4,0) → X-dominant step (1,0) instead
   of the pinned (0,4). Invisible at compile-red; surfaced at GREEN (287/288).
   Fixed with two tile reassignments before asserts 2/3; RED re-confirmed
   (assertion-red) → GREEN 4/4, 288/288.

b. **Cycle-4 was green-at-RED pin cycle** per plan ("Minimal implementation:
   none expected") — all 4 pins passed immediately against cycles 1–3 machinery,
   honestly recorded. The RunModifiers statics race (~1-in-4 full-suite runs,
   `DreamTests.RunModifiers_Defaults`) was fixed via the shared
   `[Collection("RunModifiersStatics")]` gate on SoloistTests + DreamTests —
   Risk 3's documented fallback, not the parallelism-disable alternative.

c. **WaveScriptTests TerminalTick 8522 pin held through all cycles** (leak-only
   harness; soloist beelines dx=0 down the same north lane, leaks ~8035 before
   the terminal cinderling). Risk 1's Cycle-4 re-pin fallback never needed.

d. **RunModifiers statics accessed via the type name** in Sim.cs (CS0176 fix —
   members are static; `State.Modifiers` is only a read handle). Implementation
   detail, no behavior change.

e. **`HighestDpsOrganId` seeds bestDps at −inf** so the all-statless tie returns
   the first slotted organ (pinned decision 7 / Risk 8 honored: never empty,
   never RNG).

## Out-of-scope notes (M6-001 deferrals)

- Seeds payout (`SoloistSeedPayout` 3/5 — no Seeds wallet in RunState).
- `sample_rule` consumption (soloist keeps no primary/secondary sample; death
  organ drops deferred).
- Feral archetype organ preference (C.6).
- Persistent `PlayerHighestDpsOrgan` / `FeralArchetypeOrgan` RunState tracking.
- `KnockedBack` status implementation (no Combat/Statuses.cs yet — `IsBoss` is
  the contract; boss sprite / gray-organ-on-body copy visuals deferred to
  M3a-005/M6–M7 juice).
- Wave-10 echoes (weak copies), first-loss mercy refight (M6), BalanceExport §15
  CSV (stub, separate story).

## Open issues

None blocking. Notes for step 6b (manual QA):

- GUI runs require the stale-assembly checklist: SyncData → `dotnet build` →
  restart/reload the Godot editor (or Build → Reload Current Project) → run.
- Speedless copy organ (Risk 7): an organ without `projectile_speed` gets
  Speed 0 and its shot never arrives; unreachable today (only Thorn has
  dmg/rate and Thorn has speed 10). Documented for M6-001.