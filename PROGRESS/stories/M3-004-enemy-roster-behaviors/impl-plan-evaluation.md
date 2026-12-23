---
story-key: M3-004-enemy-roster-behaviors
step: 4
subject: PROGRESS/stories/M3-004-enemy-roster-behaviors/impl-plan.md
subject-revision: cc40fb9 + 8a27ea32
evaluated-at: 2026-12-23 20:03
---

# Implementation Plan Evaluation: M3-004-enemy-roster-behaviors

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** All 8 acceptance criteria from `story-plan.md` map to
   ≥1 named test cycle via the explicit criterion→test table: AC 1 → Cycle 1
   (`EnemyStatsDataTests.Run_LoadsAllSixMvpEnemies` + fail-fast armor pin);
   AC 2 → Cycle 2 (`DamagePipeline_ArmorReducesFlat` + armor-0 identity +
   overkill clamp); AC 3 → Cycle 3 (`Flying_BeelinesStraightAcrossBlockedTiles`
   + axis-rule tie pin); AC 4 → Cycle 4
   (`Burrower_TunnelsPastWall_LatchesFirstOrganismLine_Surfaces` + never-latch
   pin); AC 5 → Cycle 5 (steal-from-Mature-only, flee-direction, carry-state
   serialization) + Cycle 6 (`ThiefCarry_KillDropsSample_Guaranteed`,
   `ThiefLeak_LosesSample`); AC 6 → Cycle 6 (`DropTests`: first-kill no-draw,
   exact draw count, cap/overflow, drops-stream-only, Id-order integration);
   AC 7 → Cycle 7 (`Targeting_AirEligibility_DataDriven` +
   `HumKillsAshMoth_Integration`); AC 8 → Cycle 8 (19-property envelope pin,
   snapshot/restore of new fields, `Determinism_DropSequenceIdenticalSameSeed`,
   `CombatPath_DrawsNoRng` rewrite, both suites green). AC 5's steal-target
   determinism is covered by construction (slot order, no RNG) plus the
   snapshot/restore carry pin; AC 8's manual headless/GUI checks are correctly
   deferred to step 6b with the stale-assembly checklist noted.

2. **TDD ordering — PASS.** Every one of the 8 cycles states the failing test
   first (checkbox), then the minimal implementation, then red→green verify
   with an exact-class-name `--filter`, and asserts the full suite stays green
   after each cycle. Cycle 8 is test-only (no production code expected) —
   correct, since RunState serializes wholesale into the v1 envelope and the
   drops stream position is already captured/restored (verified:
   `RunCheckpoint.cs` lines 160/235 capture and restore `drops` since M3-003).

3. **Realism — PASS.** All referenced existing files/tests verified in the
   repo: `MovementArchetypes.cs` (Flying/Burrower `NotSupportedException` stubs
   marked M3-004), `DamagePipeline.cs` line 25 `TODO M3b — Husk armor`,
   `Targeting.cs` ground-only filter with reserved `stats` param, `Enemy.cs`
   (`EnemyStats` trailing-optional record, no Armor yet), `Sim.cs` (hardcoded
   `new GroundMovement()` at line 797, spawn block line ~780 with
   `Movement = stats.Movement`, corruptor post-transition hook lines 805–821,
   Id-order death sweep slot (d) lines 1069–1079 with `RecordCorpseDeath`,
   fire site line 1013 calling `SelectTarget`, `FireProjectile` line 1153
   scaling Dmg by the band multiplier), `RunState.cs` (exactly 17 properties
   today → 19 with `Samples`/`FirstKilledTypes`), `Run.cs` (enemies.json
   loader, `MapLoadException` fail-fast pattern), `RunCheckpoint.cs`,
   `OrganCatalog.cs` (`ReadOptionalInt`/`ReadOptionalDouble` helpers to mirror
   for `ReadOptionalBool`), `data/enemies.json` (all 6 MVP enemies + soloist
   plain stat-block + `sample_drops` 0.25/6/5/thorn+lure; husk armor is the
   only new key), `data/organs.json` (hum kind string, no `hits_air` yet),
   `data/fertility.json` (1.25 band grounds Decision 1's 12×1.25=15→12-vs-
   armor arithmetic). Tests verified: `EnemyStatsDataTests`
   (`Run_LoadsHuskCorruptorStats`/`Run_LoadsWave5To12EnemyStats` exist to
   extend), `CombatTests` (`CombatPath_DrawsNoRng` at line 602 with seeds
   1234/9999 over a wave-1 run — the churn analysis is correct: wave 1 = 6
   cinderlings per `EnemyMarchTests`, repeat-kill drops draws diverge racks
   across seeds; `MakeIsolatedCombatRun` exists at line 160 for the
   single-kill rewrite; `DamagePipeline_StubHooksAreNoOps` and
   `Targeting_IgnoresFlyingEnemy` exist), `CheckpointTests` ("all 17
   properties" pins at lines 126/211 — the 17→19 churn is the only structural
   pin; grep confirms NO literal 64-hex hash pins in `tests/`),
   `DeterminismTests` (hashes computed dynamically via `RunCheckpoint.Hash`),
   `EnemyMarchTests` sealed-lane fixture (13×9, Heartwood [12,8], vent_north
   [12,0], columns 11–13 rows 0–7 — matches Cycle 3's fixture description).
   New files (`EnemyBehaviorTests.cs`, `DropTests.cs`,
   `Economy/SampleRack.cs`) are clearly new. Test commands are exactly
   `dotnet build BLOOMFALL.sln` / `dotnet test tests/Bloomfall.Sim.Tests`
   (+ `tests/Bloomfall.Game.Tests` where AC 8 explicitly requires both suites).

4. **Boundaries — PASS.** No Godot references anywhere in the plan — all
   changes live in `Bloomfall.Sim` (net8.0, zero Godot deps); all game numbers
   come from `data/` (husk `armor: 3` with a `$comment_m3_004_tuning`
   provenance line matching the M2-003/M3-002 pin pattern, additive `hits_air`
   bool on hum, `sample_drops` block already in data); new `SampleRack.cs`
   sits in `Economy/` per ARCHITECTURE §2 and is wired from the `Run.cs`
   loader; tick order stays pinned (spawn → move → combat → leak → defeat →
   trickle) with drops resolving inside CombatStep slot (d), Id order, before
   leak — no reordering.

5. **Determinism — PASS.** Drop draws: exactly one `Rng.Chance(0.25)` per
   repeat kill, `drops` stream only (Decision 8), first-kill/carried drops
   draw nothing, pinned by `DropsStream_Only_Draws` (main Rng + other four
   streams unchanged) and `RepeatKill_DrawsFromDropsStream_ExactDrawCount`
   (`Rng.Chance`/`GetState` verified to exist); no unseeded `System.Random`;
   movement math integer-only (axis rule, X-wins-ties, delta-zero guard);
   flee tie-break pinned to `Vec2i.Orthogonals` order (verified to exist);
   steal choice deterministic (first slotted organ, slot order — no RNG);
   death sweep stays Id-order; `RunState` stays fully serializable (new fields
   are plain serializable state, `SampleRack` mirrors the `CompostWallet`
   shape; `CompostWallet.Grant(int)` verified for overflow→5 Compost);
   checkpoint schema stays v1.

6. **Size — PASS.** One coherent change committable as one PR on
   `sdlc/M3-004-enemy-roster-behaviors` (one commit per cycle/AC group); 8
   cycles covering exactly the enemy half of ARCHITECTURE §8 M3b, with
   Siege Bellow (M9), Soloist boss (M6-001), Spit DoT/Eye crit/Leech
   conversion, burrower targeting (M4), and the dream framework (M3-005)
   explicitly out — scope comparable to M3-002, which shipped `state: done`
   as a single story.

## Notes for implementer (non-blocking)

- Decision 1's dual arithmetic is correct and grounded: the unit test pins the
  pure pipeline (`max(0, 12 − 3) = 9`), while the live golden run scales Thorn
  Dmg by the fertility band (`Sim.cs:1153`, 1.25 band in `data/fertility.json`)
  → 15 − 3 = 12/hit vs a Husk; any new husk timing test must use the
  armor-adjusted arithmetic (90 HP → 8 hits), as Risk 4 says.
- `CombatPath_DrawsNoRng` rewrite: `MakeIsolatedCombatRun` is currently not
  seed-parameterized — add the seed param (trivial helper change) and keep the
  single-cinderling/first-kill form so the first-kill guarantee draws nothing.
- `Determinism_IdenticalStateSameSeed` (same seed) stays green under drops —
  same seed means identical draws; only the cross-seed test churns.
- Cycle 1's armor fail-fast (`enemy_armor_invalid`) should follow the
  `MapLoadException(path, key, rule, message)` contract already used in
  `Run.cs`/`OrganCatalog.cs`.
- Step 6b: `data/enemies.json` + `data/organs.json` change → SyncData before
  any Godot run, then build → editor reload → run (standing stale-assembly
  checklist).