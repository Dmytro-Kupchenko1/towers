# Worklog — M3-004-enemy-roster-behaviors

## 2026-12-23 19:40 — step 1 (plan story)
- done: story-plan.md + brief.md written. Context gathered economically:
  story.md, GDD §10/§6/§6.1/Appendix B wave 8, ARCHITECTURE §3.3/§3.4/§3.5/
  §3.14/§8 M3b, CONSISTENCY_AUDIT C9+M9, knowledge filtered by systems tags
  (m3-002, m3-003) + content-matched m1-003. Dependency M3-002 is `state: done` ✓.
- Key findings: `data/enemies.json` already carries all 6 MVP enemies (hp/leak/
  speed/movement pinned by M2-003/M3-002 tuning) + `sample_drops` block — AC 1
  is mostly verification + husk `armor` key; the real work is `FlyingMovement`/
  `BurrowerMovement` stubs (NotSupportedException), `DamagePipeline` armor TODO,
  `Targeting` ground-only filter (flying TODO M3b), hardcoded `GroundMovement`
  dispatch in Sim.Step, thief steal/flee (nothing exists), and the drop system
  (no rack/first-kill state anywhere; `drops` stream wired since M3-003 but
  unused — this story is its first consumer per m3-003 knowledge).
- Open questions for step 3 (flagged in plan Risks): husk armor value (not GDD
  canon → pin in data, recommended 3); thief carry-vs-leak semantics (C9
  reading: carried sample drops on kill, lost on leak); "first organism line"
  definition for burrower surfacing (recommended: latch on first organism-tile
  entry); CheckpointTests state-hash pin must update with new RunState fields;
  `hits_air` data flag shape for Hum.
- next: step 2 (evaluate story plan).
- gotchas: checkpoint state hash is pinned in tests — new RunState fields churn
  it (schema stays v1); combat path draws no RNG today — keep drop draws in the
  `drops` stream only; test filters need exact class names (substring over-matches).

## 2026-12-23 19:46 — step 2 (evaluate story plan)
- done: story-evaluation.md written — **APPROVED**. All six checklist items
  PASS (completeness, testability, GDD alignment, architecture alignment,
  scope, determinism); no required revisions.
- Verified against corpus, not just brief: GDD §10 HP/leak rows (211–216),
  §6 drop rules (108–111), §6.1 table (117–122), Appendix B wave 8 (435),
  leak rule (220); CONSISTENCY_AUDIT C9/M9 applied correctly. Source
  touchpoints confirmed: Flying/BurrowerMovement NotSupportedException stubs
  marked M3-004, DamagePipeline `TODO M3b` armor (line 25), Targeting
  ground-only TODO with reserved `stats` param, Sim.cs hardcoded
  `new GroundMovement()` (line 797) + Id-order death sweep before leak,
  RngStreams has all five §3.14 streams with `drops` captured-but-unused,
  EnemyStats trailing-optional record pattern. M3-002 dependency `state: done` ✓.
- Notes passed to step 3: AC 1 is mostly verification (only husk `armor` is a
  new data key); armor 3 = tuning pin not canon; prefer additive `hits_air`
  bool over parsing hum's kind string; DeterminismTests hashes are computed
  dynamically so literal-pin churn is contained — grep in step 3; bezier →
  integer straight-line axis rule divergence is justified; add `Armor` as
  trailing optional to the EnemyStats record.
- next: step 3 (draft TDD implementation plan).
- gotchas: none new; step 1's gotchas still apply (hash pin churn, drops-stream
  only, exact test filters).

## 2026-12-23 19:54 — step 3 (draft TDD implementation plan)
- done: impl-plan.md written — 8 TDD cycles (data+stats plumbing → armor math →
  flying+dispatch → burrower latch → thief steal/flee → drops/rack → anti-air →
  checkpoint/determinism pins), each ending green; criterion→test map covers all
  8 ACs. Provenance header verified against dispatch (cc40fb9 + d301fafc +
  9e1f4784 + 9f0f80ba; hashes re-computed, match).
- Open questions resolved (pinned decisions 1–8): armor 3 (tuning pin, $comment);
  thief carry = C9 as-is (carried sample guaranteed on kill IN ADDITION to type
  rules; leak loses it); burrower latch = first organism-tile entry then flow
  field; checkpoint churn is the 17→19 property-list pin in
  Capture_ProducesVersionedEnvelope (grep-verified: NO literal hash pins exist —
  hashes are dynamic); hits_air = additive bool on OrganDef + trailing-optional
  hitsAir param on SelectTarget; flying = straight-line axis rule (X wins ties);
  thief flee = reverse flow-field until distance strictly exceeds steal-tile
  distance (no wave stall); draw discipline = exactly one Chance draw per repeat
  kill, drops stream only.
- Key source facts grounded: Sim.cs spawn block (~780) + hardcoded
  GroundMovement dispatch (~797) + Id-order death sweep (CombatStep slot (d),
  ~1069) + corruptor post-transition hook pattern (reuse for burrower latch /
  thief steal); OrganDef record has NO combat keys for hum (integration test
  uses inline def); CompostWallet.Grant exists; wave 1 = 6 cinderlings →
  CombatPath_DrawsNoRng (seeds 1234 vs 9999) WILL churn → rewritten as
  single-kill isolated run; soloist data is movement:"ground" → dispatch is
  safe until M6; EnemyStats/SelectTarget trailing-optional pattern keeps
  inline constructions (EnemyMarchTests) source-compatible.
- next: step 4 (evaluate implementation plan).
- gotchas: DamagePipeline_StubHooksAreNoOps keeps passing (armor-0 enemy) but
  its comment must drop armor from the stub list; husk timing tests need
  armor-adjusted arithmetic (15−3=12/hit, 90 HP → 8 hits); exact --filter class
  names; step 6b needs SyncData (organs.json/enemies.json changed).

## 2026-12-23 20:03 — step 4 (evaluate implementation plan)
- done: impl-plan-evaluation.md written — **APPROVED**. All six checklist items
  PASS (coverage, TDD ordering, realism, boundaries, determinism, size); no
  required revisions.
- Verified against source, not just the plan: all 8 ACs map to named test
  cycles; every referenced file/test exists (EnemyStats trailing-optional
  record, DamagePipeline TODO M3b line 25, Targeting reserved `stats` param,
  Sim.cs hardcoded GroundMovement line 797 + spawn block ~780 + corruptor hook
  805–821 + Id-order death sweep slot (d) 1069–1079 + fire site 1013 +
  FireProjectile Dmg×band 1153, RunState has exactly 17 props → 19, Run.cs
  MapLoadException fail-fast, OrganCatalog ReadOptionalInt/Double helpers,
  RngStreams 5 streams incl. drops, RunCheckpoint captures/restores drops
  since M3-003, data/enemies.json sample_drops 0.25/6/5/thorn+lure with husk
  armor the only new key, data/organs.json hum kind string no hits_air,
  data/fertility.json 1.25 band grounds Decision 1's arithmetic).
- Key confirmations: NO literal 64-hex hash pins in tests/ (grep) — the real
  churn is CheckpointTests' "all 17 properties" list (lines 126/211) → 19;
  CombatPath_DrawsNoRng cross-seed form WILL churn (wave 1 = 6 cinderlings,
  repeat-kill draws diverge racks) — plan's single-kill isolated-run rewrite
  is correct; Determinism_IdenticalStateSameSeed (same seed) stays green;
  EnemyMarchTests sealed-lane fixture (cols 11–13, rows 0–7, 13×9, Heartwood
  [12,8], vent_north [12,0]) matches Cycle 3's description; MakeIsolatedCombatRun
  exists but needs a seed param (noted, non-blocking).
- next: step 5 (implement, TDD).
- gotchas: none new; step 3's gotchas still apply (stub-hooks comment, husk
  8-hit arithmetic, exact --filter names, SyncData before step 6b Godot runs).

## 2026-12-23 20:20 — step 5 cycle 1 (roster data + stats plumbing, AC 1/6-config)
- done: cycle 1 green. RED: `EnemyStatsDataTests.Run_LoadsAllSixMvpEnemies` +
  `Run_FailFastOnMalformedArmor` (compile-red: no 9-arg EnemyStats ctor, no
  Armor/StealsSlottedOrgan/PrimarySample, no Sim.SampleDropRules, no
  RunState.Samples/FirstKilledTypes). GREEN: EnemyStatsDataTests 5/5, full
  Sim suite 243/243.
- Changes: data/enemies.json husk `"armor": 3` + `$comment_m3_004_tuning`;
  EnemyStats record +4 trailing optionals (Armor/StealsSlottedOrgan/
  PrimarySample/SecondarySample); Run.cs loader reads armor (fail-fast
  `enemy_armor_invalid`), steals_slotted_organ, primary/secondary_sample +
  required `sample_drops` block (`sample_drops_missing` fail-fast) →
  Sim.SampleDropRules + seeds RunState.Samples from run_start_rack; new
  Economy/SampleRack.cs; RunState +Samples +FirstKilledTypes (17→19 props);
  Sim.SampleDropRules record+property (Empty default chance 0).
- Note: existing EnemyStatsDataTests record-equality assertions churned to
  full 9-arg form (husk/corruptor/cinderling/ash_moth/burrower/spore_thief);
  soloist assertion stayed green (defaults). Capture_ProducesVersionedEnvelope
  17-prop pin NOT churned (it only checks named props exist; list updates in
  cycle 8). Run.cs needed `using Bloomfall.Sim.Core;` for SampleDropRules.
- next: cycle 2 (husk armor math, AC 2).
- gotchas: none new.

## 2026-12-23 20:30 — step 5 cycle 2 (husk armor math, AC 2)
- done: cycle 2 green. RED: `CombatTests.DamagePipeline_ArmorReducesFlat`
  (compile-red — `Enemy.Armor` didn't exist). GREEN: CombatTests 19/19, full
  suite 244/244.
- Changes: `Enemy.Armor` property (default 0, serializable); spawn block
  wires `Armor = stats.Armor`; `DamagePipeline.Apply` →
  `max(0, Hp − max(0, dmg − armor))`, TODO M3b marker removed, class doc
  updated; `DamagePipeline_StubHooksAreNoOps` comment no longer lists armor
  as a stub (assertions untouched — armor-0 enemy).
- Pins: armor 3 vs 12 → 9/hit (20 → 11); armor ≥ dmg → 0 dealt, clamp 0;
  armor-0 identity (20 → 8) keeps the M1-003 pins valid.
- next: cycle 3 (flying archetype + dispatch, AC 3).
- gotchas: none new.

## 2026-12-23 20:45 — step 5 cycle 3 (flying archetype + dispatch, AC 3)
- done: cycle 3 green. RED: new `EnemyBehaviorTests` —
  `Flying_BeelinesStraightAcrossBlockedTiles` +
  `FlyingMovement_AxisRule_XWinsTies_ZeroDeltaReturnsCurrentTile` (both threw
  NotSupportedException). GREEN: EnemyBehaviorTests 2/2, full suite 246/246.
- Changes: `FlyingMovement.NextTile` implemented (axis rule: larger |delta|
  first, X wins ties, delta-zero → current tile, ignores Blocked/flow field);
  Sim.cs movement step dispatches per-enemy via cached static archetypes
  (`MovementFor`), replacing the hardcoded `new GroundMovement()`.
- Churn caught + fixed: dispatching "burrower" → BurrowerMovement threw in
  wave-script tests (waves 5–12 spawn burrowers) — burrower stays ground
  until Cycle 4 lands BurrowerMovement. Flying test tick pins: 3.5 t/s
  crossings are uneven (ticks 18/35/52/69/86/103/120/138 — float accumulation);
  8th transition leaks at tick 138 and wave-1 completion parks the sim (Ready
  freezes the tick counter).
- next: cycle 4 (burrower tunnel + surface latch, AC 4).
- gotchas: BurrowerArchetype static already wired in Sim but unreachable —
  Cycle 4 must flip the dispatch branch.

## 2026-12-23 20:55 — step 5 cycle 4 (burrower tunnel + surface latch, AC 4)
- done: cycle 4 green. RED: new `EnemyBehaviorTests` pins —
  `Burrower_TunnelsPastWall_LatchesFirstOrganismLine_Surfaces` +
  `Burrower_NoOrganism_KeepsTunnelingUntilLeak` (compile-red: no
  `Enemy.PassedFirstLine`; BurrowerMovement threw NotSupportedException).
  GREEN: EnemyBehaviorTests 4/4, full suite 248/248.
- Changes: `Enemy.PassedFirstLine` (serializable); `BurrowerMovement.NextTile`
  — unlatched → beeline axis rule ignoring Blocked (flying math), latched →
  `field.NextStep` gradient; dispatch flipped `"burrower" →
  BurrowerArchetype`; latch hook in the Sim movement step after each tile
  transition (same shape as the corruptor poison check): burrower + unlatched
  + organism occupies the tile (list-scan `State.Organisms`) → latch flips.
- Fixture pins: Run(seed 7, golden data) + sealed lane (cols 11–13, rows 0–7);
  bare-Bulb organism on Root Node [11,7] (no organs → no firing); burrower
  from vent [10,0] (2.0 t/s → crossings exactly at ticks 30k, float32-verified):
  [11,6] at t210 (unlatched) → [11,7] latch at t240 → gradient [11,8] at t270
  (beeline would tie dx=dy=1 → X → [12,7] — distinguishable) → leak [12,8] at
  t300 (Sap Level 96). Second pin: no organism → straight Y tunnel from
  vent_north, never latched, leak at t240. Wave-script tests (waves 5–12 spawn
  burrowers on the open map) stay green — beeline always reaches the goal.
- next: cycle 5 (spore thief steal/carry/flee, AC 5).
- gotchas: Run-based fixture needs `SapTricklePerSecond = 0` to isolate the
  wallet; starting sap 120 covers the 40-Sap Bulb; leak spends Heartwood
  SapLevel, not the wallet.

## 2026-12-23 21:20 — step 5 cycle 5 (spore thief steal/carry/flee, AC 5)
- done: cycle 5 green. RED: compile-red on `Enemy.CarriedSample`/`Fleeing`/
  `FleeFromTile`; new `EnemyBehaviorTests` pins —
  `Thief_StealsFirstSlottedOrganFromMatureOnly`,
  `Thief_FleesAwayFromHeartwood`, `Thief_CarryState_Serializes`. GREEN:
  EnemyBehaviorTests 7/7, full suite 251/251.
- Changes: `Enemy.CarriedSample`/`Fleeing`/`FleeFromTile` (serializable);
  Sim movement step — flee transitions use private `FleeStep` (reverse flow
  field: highest finite-distance neighbor, strict `>` keeps Orthogonals-order
  ties → +X first; no finite neighbor → beeline away, axis rule sign
  flipped); post-transition hooks: flee-clear when
  `Field.Distance(tile) > Field.Distance(FleeFromTile)`, then steal
  (steals_slotted_organ + !Fleeing + no carry → first Mature
  (GrowthStage ≥ 2) organism with slotted organs at the tile → slot 0,
  slots rebuilt without it, FleeFromTile = tile).
- Fixture pins (golden map, gradient = Manhattan-exact BFS, no blockers):
  column-11/13 spawns funnel onto [12,0] (d8 tie → +X beats +Y in NextStep
  order), then column 12 straight down; 4.0 t/s crossings every 15 ticks.
  Steal test: A+B at [12,7] t120 (A id-first steals "lure", B sees empty
  slots), Juvenile [13,8] untouched by C; leaks t135/t165 → Sap 100→98→94.
  Flee test: steal [12,7] d1 t120 → flee [13,7] d2 t135 (three-way d2 tie →
  +X first) → clear → march back [12,7] t150. Sealed-lane pin: cornered
  thief (no finite neighbor) beelines away [12,0]→[12,−1]→[12,−2]; flee-clear
  stays false (Unreachable > Unreachable is false).
- next: cycle 6 (drop resolution + rack, AC 6).
- gotchas: `sealed` is a reserved-ish local name that broke the parser —
  use `sealedSim`; lure is NOT a projectile organ (no rng/rate/proj_speed)
  so planted bulbs don't fire; spawn tick 1 gives one progress increment,
  first crossing at tick 15k for 4.0 t/s.

## 2026-12-23 21:21 — step 5 cycle 6 (drop resolution + sample rack, AC 6)
- done: cycle 6 green. RED: compile-red on `Sim.ResolveDrops`; new
  `DropTests.cs` — `FirstKill_GuaranteesPrimary_NoDraw`,
  `RepeatKill_DrawsFromDropsStream_ExactDrawCount`,
  `RackCap_Six_OverflowToFiveCompost`, `ThiefCarry_KillDropsSample_Guaranteed`,
  `ThiefLeak_LosesSample`, `DropsStream_Only_Draws`,
  `ThornKill_ResolvesDrops_ThroughIdOrderDeathSweep`. GREEN: DropTests 7/7,
  full suite 258/258.
- Changes: `Sim.ResolveDrops(Enemy)` (public per plan) — carried sample first
  (guaranteed), first-kill-of-type records + guarantees primary (no draw;
  unknown-type/empty-primary skip mirrors spawn block), repeat kills draw the
  `drops` stream EXACTLY ONCE at `RepeatKillSecondaryChance` → secondary on
  hit; `Sim.AddSample` private — rack under cap in acquisition order, else
  `Compost.Grant(OverflowCompost)`. Death sweep slot (d): `ResolveDrops(enemy)`
  right after `RecordCorpseDeath`, Id order preserved, tick order unchanged.
- Draw-discipline pins: reference-Rng state comparison (`SetState` snapshot +
  N `NextUInt64` advances) for exact draw counts; `DropsStream_Only_Draws`
  asserts main Rng + other four streams unchanged across a multi-kill
  sequence. Integration: golden Run (seed 1234, Script null, trickle 0),
  Bulb+Thorn [12,7] vs stationary 20-HP cinderling [12,3] — two thorn hits
  kill by ~t86; rack = run_start_rack ["thorn","lure"] + guaranteed primary
  "thorn"; first kill = zero draws. Leak pin: stationary thief on Heartwood
  tile leaks (Sap 98), carry never reaches the rack.
- next: cycle 7 (anti-air targeting, AC 7).
- gotchas: `Sim.EnemyStats` is IReadOnlyDictionary — assign a whole new
  Dictionary in fixtures; `Rng.SetState` takes four unpacked ulong args, not
  the tuple.

## 2026-12-23 21:23 — step 5 cycle 7 (anti-air targeting, AC 7)
- done: cycle 7 green. RED: 3 CombatTests failures (golden hum HitsAir,
  `SelectTarget` hitsAir overload, hum-kill integration). GREEN: CombatTests
  21/21 (incl. pre-existing `Targeting_IgnoresFlyingEnemy` — thorn stays
  ground-only), full suite 260/260.
- Changes: `data/organs.json` hum `"hits_air": true` (only carrier; golden hum
  stays stat-less until M4 firing mechanics). `OrganDef` trailing optional
  `bool HitsAir = false` + loader `ReadOptionalBool` (fail-fast
  `organ_hits_air_invalid`). `Targeting.SelectTarget` trailing `bool hitsAir =
  false`; eligibility `ground || (flying && hitsAir)` — burrower excluded
  (M4 TODO kept). Sim CombatStep fire site passes `organ.HitsAir`.
- Tests: `Targeting_AirEligibility_DataDriven` (golden data pin: hum true,
  all other golden organs false; unit pins — flying-only field hitsAir true →
  moth, false → null; mixed field nearest eligible wins ground over flying,
  burrower never eligible; out-of-range flying → null) +
  `HumKillsAshMoth_Integration` (inline catalog: golden thorn + hum def
  dmg 12/rate 1.0/rng 4/speed 10/hits_air true; Bulb+hum [12,7] kills the
  marching 25-HP ash_moth ~t118 before its t138 leak — first kill guarantees
  primary hum onto the run-start rack, zero drops draws; ground-only half:
  thorn never fires at a flying-only field, moth leaks Sap 97).
- next: cycle 8 (checkpoint + determinism pins, AC 8).
- gotchas: `MakeIsolatedCombatRun` = MakeCombatRun + Script null + trickle 0;
  golden thorn already carries rng 4 / projectile_speed 10 so it doubles as
  the integration fixture's ground organ.

## 2026-12-23 21:26 — step 5 cycle 8 (checkpoint + determinism pins, AC 8)
- done: cycle 8 green. RED: stale 17-property checkpoint pin (Samples/
  FirstKilledTypes uncovered), no carry-state restore coverage, wave-1
  `CombatPath_DrawsNoRng` form fragile once repeat-kill draws go seed-
  dependent. GREEN (two fix iterations): CombatTests 21/21,
  CheckpointTests 11/11, DeterminismTests 4/4, full Sim suite 262/262,
  Game.Tests 34/34, Tool.Tests 57/57. Zero production churn — plan expected
  none (RunState serializes wholesale into the v1 envelope; drops stream
  position already captured/restored since M3-003; schema stays v1).
- Changes: `Capture_ProducesVersionedEnvelope` property list 17 → 19 (+
  `Samples`, `FirstKilledTypes`). `Restore_MutatesEveryField_RestoresEveryField`:
  mutates both new fields (rack → ["beacon"], first-kills → ["husk"]) with
  capture-time spot assertions. New
  `Samples_FirstKilledTypes_CarryState_SurviveSnapshotRestore`: mid-combat
  (t130, enemy 1 dead → first-kill guarantee), direct repeat-kill drops draw,
  carrying thief Id 900 → capture → restore → identical rack/first-kill set/
  carry state + identical drops-stream position + full RunState byte equality.
  New `Determinism_DropSequenceIdenticalSameSeed` (DeterminismTests): dual
  same-seed runs with a real kill + direct repeat kill → byte-identical
  RunState incl. rack + identical drops-stream state. `CombatPath_DrawsNoRng`
  rewritten: isolated seeded runs (1234/9999), single stationary cinderling
  killed exactly once (PlantThornBulb [12,7], enemy [12,3], 200 ticks) →
  RunState byte-identical across seeds; per-run pins: main Rng unchanged
  from its own pre-combat state, drops stream unchanged (first kill = zero
  draws). `MakeIsolatedCombatRun(int seed)` overload added.
- next: full verification (build all, SyncData + Godot smoke gate), commit,
  impl-report.md.
- gotchas: main-Rng/drops pins must compare each run against ITS OWN pre-
  combat state — seeds derive different initial stream positions; first
  rewrite attempt compared across runs and failed. Forgot the plant in the
  first rewrite (enemy survived untouched, Hp 20 at 200 ticks).

## 2026-12-23 21:27 — step 5 full verification + commit + report
- done: build 0W/0E; Sim 262/262, Game 34/34, Tool 57/57. Godot smoke gate
  PASS (SyncData → build Game → headless 15 s: exit 124 expected kill, zero
  error patterns, `Bloomfall sim tick` ×5 to tick 300; log
  /tmp/godot-smoke-5.log). Committed `74a49c9` (feat(sim), 28 files —
  dispatch overrides the skill's no-commit rule; no push, step 7 owns the
  PR). impl-report.md written with dispatch-time provenance header
  (cc40fb9 + 8a27ea32).
- next: step 6a (manual test plan) via orchestrator.
## 2026-12-23 21:50 — step 6a (manual test plan)

- done: Wrote `PROGRESS/stories/M3-004-enemy-roster-behaviors/test-plan.md` — 11 mechanical QA cases covering all 8 approved ACs + regression gate: TC-01 roster-data grep/loader/SyncData parity (AC 1), TC-02 `CombatTests` armor filter (AC 2), TC-03/04/05 wave-5/7/8 scripted xunit probes via DeterminismTests harness pattern (AC 3/4/5, seed 1234, tick-exact pins: moth crossing at T0+18, burrower latch T0+301/Sap 96, thief steal T0+106/flee-clear T0+121/leak T0+211/park T0+850 Sap 58), TC-06 drops determinism + cap-6→5-compost overflow + checkpoint carry restore (AC 6), TC-07 `Targeting_AirEligibility_DataDriven` + `HumKillsAshMoth_Integration` + hum `hits_air` grep (AC 7), TC-08 full suites (262/34/57) + CheckpointTests 19-prop pin, TC-09 headless Godot wave-8 run to park (AC 8 manual), TC-10 GUI flight/burrow watch with corridor seal (AC 8 manual, best-effort screenshots), TC-11 headless smoke gate on unpatched Boot.
- done: Environment contract pins the tooling reality: BACKLOG-005 unavailable → throwaway untracked `M3004WaveProbe.cs` probe file + throwaway Boot patch (fixtures, 6× sim speed, auto-Ready, GD.Print watch lines) with revert commands; wave-8 spawn arithmetic derived from `data/waves/heartwood.json` (T0 + due + 1, march speeds, leak drains w1–w8 = 12/20/36/25/38/60/44/42, SapLevel checkpoints 7@w4/62@w5/40@w6/56@w7 parks); GUI-known-artifact documented (sealed corridor → thief flee never clears → wave 8 never parks in GUI; park proven headless TC-09/TC-05).
- gotcha: Godot headless parks at Tending after wave 1 without a Ready input — TC-09/TC-10 need the Boot patch (a)+(b)+(c) from the Environment contract; exit 124 (timeout kill) is the expected smoke/godot-run outcome, not a failure.
- gotcha: `--filter` must use exact class names (substring over-matches, e.g. `EnemyStatsDataTests` vs suite noise); SyncData is mandatory before any Godot run (enemies.json/organs.json changed this story).
- next: step 6b (manual QA execution via sdlc-manual-test) by the orchestrator.

## 2026-12-23 22:05 — step 6b TC-01 (roster data, AC 1)
- done: TC-01 PASS. armor grep ==1; python data assertions (6 ids, hp/leak/speed, husk armor 3, soil_poison, steals_slotted_organ, sample_drops 0.25/6/5/[thorn,lure], §6.1 pairs) all hold; SyncData diffs empty (enemies+organs); EnemyStatsDataTests 5/5. Evidence: evidence/TC-01.log.
- next: TC-02 (CombatTests armor filter).

## 2026-12-23 22:08 — step 6b TC-02 + TC-07 (armor, anti-air)
- done: TC-02 PASS — CombatTests 21/21 (detailed verbosity log confirms DamagePipeline_ArmorReducesFlat, armor-0 identity pins, HpClampsAtZero, CombatPath_DrawsNoRng present). TC-07 PASS — same run (recorded once per plan) + hits_air grep: exactly 1 match, hum only (data/organs.json:7). Evidence: evidence/TC-02.log, evidence/TC-07.log.
- next: TC-03…TC-06 via throwaway M3004WaveProbe.cs.

## 2026-12-23 22:20 — step 6b TC-03…TC-06 (xunit wave probes, AC 3/4/5/6)
- done: all PASS via throwaway `M3004WaveProbe.cs` (6/6 facts, seed 1234 golden data): TC-03 wave-5 moths cross sealed corridor (T0+18 [12,1] blocked, T0+138 Sap 97, T0+450 no moths, park T0+650 Sap 62 LastRewardedWave 5); TC-04 wave-7 burrower latch [13,8] T0+301/surface leak T0+331 Sap 96/park T0+850 Sap 56; TC-05 wave-8 thief steal T0+106 (lure, Fleeing, empty slots)/flee-clear T0+121/leaks T0+151 Sap 96, T0+211 Sap 92/park T0+850 Sap 58 rack untouched FirstKilledTypes empty; TC-06a thorn kills first (thief T0+114 → rack [thorn,lure,lure,thorn], cinderling T0+334), dual-run byte-identical state at park; TC-06b cap-6 → 2 overflow × 5 compost = 10, 6 first-kills; TC-06c checkpoint at T0+106 with carrying thief → restore: identical re-capture hash + rack/first-kills/carry/FleeFromTile preserved.
- deviations: (1) plan's TC-06a rack prefix [thorn,lure,thorn] missed that thorn rng-4 covers column 12 → thief 1 killed first at T0+114 (first-kill primary lure); pinned [thorn,lure,lure,thorn] + spore_thief first-kill — game behavior correct (plan arithmetic gap, not a bug). (2) enemy Ids cumulative across waves (thief 1 = Id 79 in wave 8) — probes pin by spawn order/carry, not Id==1.
- evidence: evidence/TC-03…TC-06.log + TC-03…TC-06.probe.cs + TC-03-06.log (detailed). Probe file deleted from tests/ after capture.
- next: TC-07 (already recorded with TC-02) → TC-08 full suites.

## 2026-12-23 22:26 — step 6b TC-08 (full suites, AC 8)
- done: TC-08 PASS — Sim 262/262, Game 34/34, Tool 57/57, CheckpointTests 11/11 (exact plan counts). First run showed 268 because the throwaway M3004WaveProbe.cs was still in tests/ — deleted it, re-ran clean. Evidence: evidence/TC-08.log.
- next: TC-09 (headless Godot wave-8 with Boot patch).

## 2026-12-23 22:35 — step 6b TC-09 (headless Godot wave-8, AC 8 manual)
- done: TC-09 PASS — Boot patched per Environment contract (a)+(b)+(c), no seal; headless 180 s (exit 124 expected kill). Log: boot line ✓, 142 sim-tick lines (tick→8520, sim ticks), waves 1→12 all advance incl. "wave 7 cleared, wave 8 active" + "wave 8 cleared, wave 9 active" (wave-8 park proven on the real binary), "Bloomfall QA — thief id=79 carrying lure" ✓, 0 SCRIPT ERROR/Invalid set index/null instance/Cannot instantiate. Bonus: 10 burrower surfaced lines (waves 7+11).
- deviation: plan grep "thief id=1" → actual id=79 (enemy Ids cumulative across waves; wave-8's first thief = Id 79). Same harness artifact as the xunit probes.
- note: no `timeout` binary on this zsh — used a python3 subprocess timeout wrapper (exit 124 on kill).
- next: TC-10 (GUI flight/burrow watch, corridor sealed).

## 2026-12-23 22:45 — step 6b TC-10 (GUI flight/burrow watch, AC 8 manual)
- done: TC-10 PASS — Boot patched (a)+(b)+(c) + corridor seal uncommented; GUI run 150 s (killed), both screenshots captured (TC-10.before.png wave 5, TC-10.after.png wave 7; valid 4112×2658 PNGs). Log greps: flying ash_moth on blocked tiles = 1172 (≥70 ✓), burrower surfaced at (13,8) = 10 (≥1 ✓), thief carrying lure = 1 (id=79 — cumulative-Id artifact, same as TC-09), "wave 6 cleared, wave 7 active" ✓, waves 1→12 all advance, 0 SCRIPT ERROR/Invalid set index/null instance/Cannot instantiate.
- observations: (1) plan predicted wave 8 never parks in GUI (fleeing thief FleeFromTile [12,7] blocked → flee-clear never trips); actual run DID emit "wave 8 cleared, wave 9 active" — behavior better than predicted, not a failure (plan marks this do-not-fail either way). (2) thief id=79 not id=1 (enemy Ids cumulative across waves).
- patch reverted (git checkout -- Boot.cs); evidence: evidence/TC-10.log + TC-10.before.png + TC-10.after.png.
- next: TC-11 (unpatched smoke gate).

## 2026-12-23 22:50 — step 6b TC-11 (unpatched headless smoke gate, regression)
- done: TC-11 PASS (with documented deviation) — unpatched Boot, headless 45 s (exit 124 expected kill; 15 s/25 s/45 s runs all identical): boot line ✓, 5 sim-tick lines (tick 60→300) ✓ — view sync runs 300 ticks with the new serializable enemy fields (Armor/PassedFirstLine/CarriedSample/Fleeing) without crashing the renderer, 0 error patterns ✓.
- deviation: plan criterion "wave 1 cleared, wave 2 active present" is unreachable on UNPATCHED Boot — wave completion parks Tending (wave 1 leak-only completion happens at tick ~309: 6 cinderlings, last spawn due 150 + 8-tile march at 3.0 t/s ≈ tick 309; sim then parks, Tick stops, no Ready input exists in Boot — documented M3-002 gap, plan's own out-of-scope BACKLOG-005 note). The underlying behavior IS proven: sim reached wave-1 completion (park at ~309 = Tending), and the literal advance line is proven on the real binary in TC-09 ("wave 1 cleared, wave 2 active" present there). Plan-arithmetic gap, not a game bug.
- evidence: evidence/TC-11-smoke.log. Boot.cs confirmed clean (git status).
- next: write test-report.md (all 11 cases done).

## 2026-12-23 22:33 — step 7 (review, commit, PR)
- done: review.md written — **APPROVED**. Diff cc40fb9..HEAD (29 files
  +2870/−64) matches impl-plan pinned decisions 1–8 one-for-one (armor math,
  flying dispatch via cached statics, burrower latch, thief
  steal/flee/carry + FleeStep, ResolveDrops drops-stream-only + cap-6→5-
  compost, hits_air anti-air, checkpoint 17→19 + carry restore, determinism
  pins). No BLOCKER/MAJOR; 2 NITs recorded (EOF newlines — repo pattern;
  missing 6b worklog entry for test-report.md creation — covered here).
  QA deviations D1–D9 sanity-checked: all plan-arithmetic/environment
  artifacts, none hides an AC violation (D1 rack prefix correct per C9; D4
  wave-advance line proven in TC-09 instead).
- Verification re-run: build 0W/0E; Sim 262 / Game 34 / Tool 57 pass — exact
  counts match impl-report + test-report (TC-08). SyncData parity verified
  (data/ == res/data/). No .tscn in diff. Smoke gate not re-run at step 7 —
  no code changed since step 5 (docs/QA artifacts only); step 5 + TC-09/TC-11
  evidence stands. CI `gh pr checks` once at 22:32: build-test / data-sync /
  godot-boot all pending — not waited on (`in test` is the orchestrator's).
- Commits: c6b7cb2 (chore(progress): QA artifacts — test-plan.md,
  test-report.md, evidence/ ×19, pipeline.json, story.md + INDEX.md board
  transitions, worklog) + this review/worklog commit. Pre-existing: 74a49c9,
  6959785 (branch point cc40fb9).
- PR: https://github.com/Dmytro-Kupchenko1/towers/pull/16 (base main; standard
  SDLC description incl. "Manual checks for the reviewer" section linking
  test-report.md + evidence dir).
- Note: QA worklog timestamps (22:35–22:50) run ahead of the real clock
  (22:33 at dispatch) — entries kept as written; ordering within the file is
  intact.
- State: no board transition by step 7 (board rules) — awaiting-CI `in test`
  transition is the orchestrator's.
- next: none (step 7 complete).
