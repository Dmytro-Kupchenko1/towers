---
story-key: M3a-004-soloist-minimal-boss
step: 4
subject: PROGRESS/stories/M3a-004-soloist-minimal-boss/impl-plan.md
subject-revision: af365c7 + 49b5d93f
evaluated-at: 2026-12-24 22:17
---

# Implementation Plan Evaluation: M3a-004-soloist-minimal-boss

## Verdict: APPROVED

The 5-cycle TDD plan (4 RED/GREEN + finish) is complete, correctly ordered,
covers all 10 acceptance criteria, and every repo fact it builds on was
re-verified against the actual source/data. The plan's new step-3 finding
(Targeting excludes non-ground movement strings) is independently confirmed
and correctly pinned with a test in Cycle 1.

## Checklist results

1. **Coverage — PASS.** The Criterion → test map covers all 10 ACs with ≥1
   concrete named test each: AC 1 → C1 (`BossMovement_BeelinesAxisRule_XWinsTies`,
   `Soloist_SpawnsDueZero_MarchesSealedLaneToHeartwood`); AC 2 → C1
   (`Soloist_GoldenData_BossFlagsPinned`) + C4 serializability pin; AC 3 → C2
   (`Thresholds_Standard_FireOnceAt300_180_60`, `Thresholds_BurstCross_200to50_FiresCrossedThresholdsOnce`);
   AC 4 → C2 (`HighestDps_ThornWins_StatlessTiesScanOrder`); AC 5 → C2 (three
   `Rewrite_*` tests incl. tie + fizzle cases); AC 6 → C2 (standard fraction-0
   and Enraged `Spawn120_Thresholds120_90_60_30_FourRewrites`); AC 7 → C4
   (`Wave12_EscortSquads_DuesCountsAndStatsPin`); AC 8 → C3 (`SoloistDeath_Pays60Compost_GiantPileMembers3`
   + `NonBossDeath_SoloPileUnchanged_NoCompost` regression); AC 9 → C3
   (`Wave12_SoloistAndEscortsDead_LandsVictory_NoSapReward`); AC 10 → C4
   (`SoloistFight_DrawsNoRng_StreamPositionsUnchanged`,
   `Determinism_TwoSoloistRuns_IdenticalStateHash`,
   `MidFightCheckpoint_BossState_RoundTripsBitIdentical`).

2. **TDD ordering — PASS.** Each of Cycles 1–3 states the failing tests first,
   then the minimal implementation, then a RED→GREEN verify; the suite stays
   green between cycles (C1 carries the `EnemyStatsDataTests` L84/L119 churn in
   the same commit as the data flip, as the evaluator note required). Cycle 4 is
   explicitly pin-only ("minimal implementation: none expected") with the RED
   reframed as a C2/C3 defect to fix — an honest, documented deviation for a
   determinism/checkpoint pin cycle, acceptable. Cycle 5 is the finish cycle
   (full verification + Godot headless smoke + impl-report).

3. **Realism — PASS.** All referenced files/pins exist and were verified:
   `src/Bloomfall.Sim/Boss/` exists and is empty (`.gitkeep` only);
   `EnemyBehaviorTests.SealedGoldenGrid()` with Heartwood [12,8] / vent_north
   [12,0]; `EnemyStatsDataTests` soloist pins at L84/L119
   (`new EnemyStats(300, 25, 1.0f, "ground")`); `CheckpointTests`
   `Capture_ProducesVersionedEnvelope` pins 19 properties (RunState currently
   has 22 — verified) and `MidCombatRestore_ProjectilesInFlight_DualRunIdentical`
   exists; `RngStreams.StreamNames` has exactly the five §3.14 streams;
   `RunCheckpoint.CaptureJson/Hash/Restore` exist; DreamTests statics
   set/reset (try/finally) pattern exists; WaveScriptTests pins wave-12 arm
   7553, soloist spawn 7554, escort squads 7853–8063 / 8093–8303, TerminalTick
   8522; `Projectile` carries `TargetEnemyId`/`Dmg`/`Travelled`/`Speed`/
   `OriginTile` (TargetOrganTile is the new field); enemy Ids start at 1
   (`++_nextEnemyId`), so `TargetEnemyId = 0` is a safe sentinel; `_projectilePool`
   + `FireProjectile` pattern exists. Exactly 23 inline `new EnemyStats(`
   constructions in the test suite — the plan's count is exact. Test commands
   are the canonical `dotnet build BLOOMFALL.sln` / `dotnet test
   tests/Bloomfall.Sim.Tests` with the exact `FullyQualifiedName~SoloistTests`
   filter (over-match hazard documented).

4. **Boundaries — PASS.** All new code is in `Bloomfall.Sim` (net8.0, zero
   Godot); Godot appears only in the Cycle-5 headless smoke gate. Game numbers
   live in `data/enemies.json` (`movement: "boss"` flip, `boss: true` already
   present, new `death_compost: 60` / `corpse_members: 3`); the loader consumes
   them with the existing `soil_poison` default-false + armor fail-fast
   patterns (verified in Run.cs ~L76–112). `Boss/Soloist.cs` matches
   ARCHITECTURE §2 layout. The threshold ratios (`maxHp * 3 / 5`, `maxHp / 5`,
   Enraged `startHp / count` integer division) are documented as GDD Appendix B
   spec readings derived from data-driven base max HP + RunModifiers, not new
   tunables — defensible under the data-driven rule. Wiring runs through the
   existing Sim spawn block (~L985) and CombatStep slots.

5. **Determinism — PASS.** Copy/rewrite is pure arithmetic + table lookup with
   zero RNG draws and no new stream (five named streams verified; no
   `soloist-copy`). DPS scan is a double multiply with strict-`>` scan-order
   tie-break — inside §3.14's `+ − × ÷ sqrt` + table-lookup envelope, no
   transcendentals. Float traps pinned: integer ratios for {300,180,60},
   epsilon `1e-9` + integer division for Enraged {120,90,60,30} (0.4×300=120,
   120/4=30). Boss state (`IsBoss`, `CopiedOrganId`, `RewritesFired`) lives on
   `Enemy`, riding `RunState.Enemies` wholesale — no new RunState property, no
   checkpoint property-list churn (19-pin untouched), mid-fight round-trip
   pinned. RunModifiers read via `State.Modifiers` with DreamTests-style
   statics reset discipline.

6. **Size — PASS.** One coherent change: one movement archetype impl + dispatch
   case, one new `Soloist.cs`, two Sim.cs hooks (threshold slot in CombatStep,
   payout in the Id-order death sweep) + spawn start-fraction hook, three loader
   keys, additive trailing-optional record fields, one new test file plus small
   pin churn. Committable as one PR on `sdlc/M3a-004-soloist-minimal-boss`.

## Findings (repo verification)

- **Targeting finding independently confirmed (the step-3 new discovery).**
  `Targeting.SelectTarget` (Combat/Targeting.cs L45) eligibility is
  `Movement != "ground" && !(Movement == "flying" && hitsAir)` → skip; a
  `"boss"`-movement soloist is untargetable by ground organs. The plan's
  one-line `"boss"` always-eligible addition is pinned in Cycle 1's
  implementation with the dedicated test `BossMovement_TargetedByGroundOrgans`
  (Thorn range 4 picks the marching soloist) — exactly where it must land,
  since the AC 9 kill path depends on it. Burrower stays ineligible (existing
  pins untouched).
- `MovementFor` (Sim.cs L92–97) verified: flying/burrower/default-ground only,
  no `"boss"` case; `BossMovement` (MovementArchetypes.cs L72–76) verified to
  throw `NotSupportedException`; `FlyingMovement` (L34–45) is the axis-rule
  math to copy (larger |delta| first, X wins ties, delta-zero returns current
  tile) — the plan's BossMovement = Flying-math decision matches ARCHITECTURE
  §3.3 "ignores branches entirely".
- `EnemyStats` verified: positional record, trailing optionals from position 4
  (Enemy.cs L87–89). The plan's pinned soloist construction
  `new EnemyStats(300, 25, 1.0f, "boss", false, 0, false, "", "", true, 60, 3)`
  matches the record order with `IsBoss`/`DeathCompost`/`CorpseMembers` as
  trailing optionals after `SecondarySample` — source-compatible with all 23
  inline constructions.
- `data/enemies.json` soloist verified: `boss: true` present but unconsumed,
  `movement: "ground"` (flips to `"boss"`), hp 300 / leak 25 / 1.0 t/s,
  `sample_rule` unconsumed; `death_compost`/`corpse_members` are new keys.
- Wave-12 table verified (heartwood.json L77–84): soloist vent_north due 0 +
  2×8 cinderlings vent_east dues 300/540. (Plan cites L77–83; the table spans
  L77–84 — trivial off-by-one, no impact.)
- `data/organs.json` verified: only Thorn carries `dmg`/`rate` (12 × 1.0 = 12
  DPS) with `rng: 4` / `projectile_speed: 10` — the all-zero-DPS tie-break and
  speedless-organ fallbacks (Risks 7/8) are correctly scoped as unreachable-
  today.
- CombatStep internal order verified (Sim.cs L1259–1351): (a) cooldown/fire →
  (b) projectile travel/hit → (c) pile aging → (d) Id-order death sweep with
  `RecordCorpseDeath` + `ResolveDrops`. The plan's threshold slot between (b)
  and (c)/(d) matches AC 3 ("after projectile damage, before death sweep"),
  and the spawn block (L973) runs before CombatStep (L1086) in the same Step,
  so the 100% threshold fires on the spawn tick as pinned.
- `RecordCorpseDeath` verified (Sim.cs L1409–1413): records a solo pile
  (Members 1) and merges only piles within Chebyshev ≤ 1 — the evaluator's
  note-1 concern is real and the plan's direct-seed-at-`corpse_members: 3`
  approach (pinned decision 10) is the correct resolution.
- RunModifiers verified static with defaults `SoloistStartHpFraction` 0,
  `SoloistRewriteCount` 3, `EnragedSoloist` false — the plan's fraction-0 →
  full-HP reading (Risk 7, documented in code) matches the M3-005 pinned
  semantics.
- Victory terminality verified (Sim.cs L1152–1158: `Script.HasWave(wave + 1)
  ? ... : RunPhase.Victory`; wave 12 absent from `WaveSapRewards` — comment at
  L1154 confirms). AC 9 is pin-only as planned.
- RunState verified at 22 properties vs the 19-property checkpoint pin — the
  plan's "no new RunState property, fields ride wholesale" strategy keeps the
  envelope untouched.
- Cycle-1 WaveScriptTests 8522 risk: the harness runs on the golden map
  (leak-only), where the north lane column 12 is open, so ground-flow and
  beeline tile transitions coincide and the pin should hold; Risk 1's Cycle-4
  investigate-and-re-pin fallback is explicit. Minor internal tension: Cycle 1's
  verify demands the full suite green including 8522, while Risk 1 defers a
  shift to Cycle 4 — the fallback is documented and defensible; not a blocker.

## Notes for implementer (carried from steps 1–3, re-confirmed)

1. Giant pile: seed directly at `corpse_members: 3` (lone soloist death would
   otherwise yield Members 1 via `RecordCorpseDeath`).
2. M2-001 45 s decay grant also applies to the giant pile — no double-count
   with the immediate 60 Compost; keep `CorpseDecayTests` green.
3. `EnemyStats` new fields must stay trailing optionals; churn
   `EnemyStatsDataTests` L84/L119 in the same commit as the data flip.
4. `SoloistStartHpFraction == 0` → full HP reading must be documented in code.
5. Test filters: `FullyQualifiedName~SoloistTests` (substring over-match
   hazard); stale-assembly checklist (SyncData → build → editor reload) before
   any GUI verdict.
6. RunModifiers statics: try/finally reset to D4 defaults in SoloistTests
   (DreamTests pattern); if parallel-class flake appears, gate into one xunit
   collection.

VERDICT: APPROVED — PROGRESS/stories/M3a-004-soloist-minimal-boss/impl-plan-evaluation.md