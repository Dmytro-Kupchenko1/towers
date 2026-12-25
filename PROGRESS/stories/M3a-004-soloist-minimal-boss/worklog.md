# Worklog — M3a-004-soloist-minimal-boss

## 2026-12-24 21:34 — step 1 (planner)
- done: story-plan.md + brief.md written. Context gathered economically:
  story.md, GDD §10/A.9/§6.1/Appendix B (boss block + dreams table),
  ARCHITECTURE §2/§3.3/§3.5/§3.11/§3.14, CONSISTENCY_AUDIT M7 + boss payout,
  knowledge filtered by touchpoints (m3-002, m3-003, m3-004, m3-005, m2-001).
  Dependencies M3-002 + M3-004 both `state: done` ✓.
- Key findings: wave-12 table already spawns soloist (vent_north due 0) +
  2×8 Cinderling escorts (vent_east dues 300/540); enemies.json soloist pins
  {300 HP, leak 25, 1.0 t/s, movement "ground", boss: true (unloaded),
  sample_rule (unconsumed)}; `src/Bloomfall.Sim/Boss/` empty; `BossMovement`
  stub throws NotSupportedException and has NO dispatch entry in `Sim.MovementFor`
  (switch has ground/flying/burrower/default-ground only); RunModifiers soloist
  hooks exist (M3-005) with `SoloistStartHpFraction` default 0 (pinned reading:
  >0 = Enraged start fraction, 0 = full HP); NO `DpsCalculator.cs`, NO
  `Combat/Statuses.cs` (KnockedBack unimplemented — AC 2 is a flag contract);
  NO Seeds wallet in RunState (Seeds payout deferred to M6-001); view code has
  no movement-string dispatch (movement "boss" is sim-only); only Thorn has
  dmg/rate in data/organs.json (12 × 1.0 = 12 raw DPS; statless organs = 0).
- Pinned decisions (flagged for step 2): BossMovement = axis-rule beeline
  ignoring Blocked (Flying math); copy fires one pooled projectile at the
  nearest organism, no mechanical bite (organisms have no HP, GDD C.1);
  highest-DPS = raw dmg×rate, tie → scan order, all-zero → first slotted organ;
  thresholds as integer HP points {300,180,60} standard / {120,90,60,30}
  Enraged, checked in CombatStep after projectile damage before death sweep;
  copy is draw-free — NO new `soloist-copy` stream (avoids checkpoint envelope
  churn); boss state lives on `Enemy` (serializable, no new RunState property);
  death payout data-driven (`death_compost: 60`, `corpse_members: 3` = existing
  formation threshold).
- Open questions for step 2 (in plan Risks): beeline vs flow-over-walls movement
  reading; projectile-fire vs pure-state copy; all-zero-DPS copy semantics;
  Seeds-wallet deferral confirmation; EnemyStats record churn on
  `EnemyStatsDataTests` soloist pins (movement + new fields).
- next: step 2 (evaluate story plan).
- gotchas: dispatch subject-revision `af365c7 + 5d9cc8e9` copied verbatim, but
  local recompute of story.md sha256 gives first-8 `70c938fc` — orchestrator may
  have hashed a different revision; reconcile at verification. Test filters need
  exact class names (substring over-match, e.g. `~Rng` → `CombatPath_DrawsNoRng`).
  `EnemyStats` is a positional record — keep new fields as trailing optionals
  (M3-004 pattern) or inline test constructions break. Checkpoint
  `Capture_ProducesVersionedEnvelope` property-list pin is the churn point —
  avoid new RunState properties/RNG streams here.

## 2026-12-24 21:49 — step 2 (evaluator)
- done: story-evaluation.md written. Verdict: APPROVED. Checklist 1–6 all PASS
  (determinism also PASS); no required revisions.
- Verified against repo: wave-12 table (soloist vent_north due 0 + 2×8
  cinderlings vent_east dues 300/540), enemies.json soloist pins (300/25/1.0,
  `boss: true` present but unconsumed, movement "ground"), MovementFor has no
  "boss" case + BossMovement NotSupportedException stub, Boss/ dir empty,
  RunModifiers hooks exist (fraction default 0, rewrite count default 3),
  no DpsCalculator.cs / no Combat/Statuses.cs / no Seeds in RunState, only
  Thorn has dmg/rate (12×1.0), EnemyStats positional record w/ trailing
  optionals + soloist pins at L84/L119, RecordCorpseDeath ≥3 merge rule,
  wave-12 Victory terminality + absent from WaveSapRewards.
- Key implementer note: AC 8 pile — RecordCorpseDeath records Members=1 solo
  and merges only adjacent piles; a lone soloist death would fail the
  "Members ≥ 3" pin, so seed the pile directly at `corpse_members: 3`.
- Provenance: dispatch subject-revision `af365c7 + bcabd9a6 + 5f0bb18b` copied
  verbatim (supersedes step-1's `5d9cc8e9` mismatch; orchestrator reconcile).
- next: step 3 (draft TDD implementation plan).
## 2026-12-24 22:07 — step 3 (planner)
- done: impl-plan.md written. 5 TDD cycles (C1 movement/dispatch/targeting/
  data-flip/flags; C2 thresholds+start-fraction+DPS-scan+copy-projectile;
  C3 death-payout+giant-pile+Victory; C4 determinism+checkpoint+escort pin;
  C5 finish full verification + Godot headless smoke). ≥4 cycles → step 5
  split-orchestrator mode.
- Re-verified touchpoints: MovementFor no "boss" case + BossMovement stub;
  NEW FINDING — Targeting.SelectTarget eligibility (ground | flying&&hitsAir)
  makes a "boss"-movement soloist untargetable; plan pins a one-line "boss"
  eligibility addition (kill path AC 9 needs it). CombatStep slot pinned
  between (b) projectile travel/hit and (c)/(d) aging/death sweep — spawn
  step runs before CombatStep in the same Step, so the 100% threshold fires
  on the spawn tick. Checkpoint: RunState has 22 properties but the pin checks
  19 by presence (M3-005 added 3 without churn) — new Enemy/Projectile fields
  ride wholesale, no envelope change. RunModifiers statics: DreamTests
  set/reset pattern adopted for SoloistTests.
- Pinned decisions: BossMovement = FlyingMovement axis-rule math; copy shot =
  pooled projectile with TargetEnemyId 0 sentinel + new TargetOrganTile field,
  fizzle on arrival (no organism HP, GDD C.1); thresholds integer math
  {300,180,60} standard / {120,90,60,30} Enraged (float traps 0.3×300=89.99…
  avoided via integer ratios + 1e-9 epsilon); giant pile seeded directly at
  corpse_members 3 (evaluator note 1); death payout DeathCompost>0 →
  Compost.Grant in the Id-order sweep; Victory = existing step 5b pin only.
- next: step 4 (evaluate implementation plan).

## 2026-12-24 22:17 — step 4 (evaluator)
- done: impl-plan-evaluation.md written. Verdict: APPROVED. Checklist 1–6 all
  PASS; no required revisions.
- Verified against repo: MovementFor no "boss" case + BossMovement stub +
  FlyingMovement axis math; NEW step-3 finding confirmed — Targeting.cs L45
  eligibility excludes "boss" (untargetable without the one-line fix); plan
  pins it in Cycle 1 with `BossMovement_TargetedByGroundOrgans`. EnemyStats
  positional record trailing optionals (L87–89) + pinned 12-arg soloist
  construction matches record order; exactly 23 inline `new EnemyStats(` in
  tests. enemies.json soloist (boss true unconsumed, movement ground, 300/25/
  1.0); wave-12 table L77–84 (plan says L77–83, trivial); organs.json Thorn
  only dmg/rate (12×1.0, rng 4, speed 10); RunModifiers statics defaults 0/3/
  false; CombatStep order (a)–(d) L1259–1351 + spawn-before-CombatStep (100%
  threshold on spawn tick); RecordCorpseDeath solo-pile L1409–1413 (direct-seed
  at corpse_members 3 correct); 22 RunState properties vs 19-property
  checkpoint pin; RngStreams 5 named streams; RunCheckpoint CaptureJson/Hash/
  Restore + MidCombatRestore dual-run pin exist; DreamTests statics reset
  pattern exists; WaveScriptTests 7553/7554/7853–8063/8093–8303/8522 pins.
- Minor non-blocking notes: Cycle-1 "full suite green incl. 8522" vs Risk 1's
  Cycle-4 re-pin fallback — documented tension, acceptable; Cycle 4 pin-only
  (no RED) explicitly framed as C2/C3-defect check.
- Provenance: dispatch subject-revision `af365c7 + 49b5d93f` copied verbatim.
- next: step 5 (implement, split-orchestrator mode — 5 cycles ≥ 4).

## 2026-12-24 — step 5 (orchestrator, split mode)
- done: setup. Branch sdlc/M3a-004-soloist-minimal-boss checked out at af365c7
  (dispatch-verified). Provenance computed once: HEAD af365c7, impl-plan.md
  sha256 first-8 49b5d93f → subject-revision `af365c7 + 49b5d93f` (matches
  dispatch + step-4 record). 5 cycles (C1–C4 TDD + C5 finish) → split mode,
  RED/GREEN workers per cycle. No cycles done yet → resume at Cycle 1.
- next: cycle 1 RED (sdlc-test-implementer).

## 2026-12-24 22:33 — step 5 cycle 1 RED
- done: cycle 1 red (compile-red, tests/Bloomfall.Sim.Tests/SoloistTests.cs).
- Tests written/changed:
  - NEW tests/Bloomfall.Sim.Tests/SoloistTests.cs (4 tests, EnemyBehaviorTests
    sealed-lane fixture pattern): BossMovement_BeelinesAxisRule_XWinsTies
    (axis rule, X-wins-ties, delta-zero current tile, beeline onto sealed
    tile); Soloist_SpawnsDueZero_MarchesSealedLaneToHeartwood (due 0 → spawn
    tick 1 at [12,0]; 1.0 t/s float-exact crossings ticks 61/121/…/481 —
    computed float32 accumulation, matches the EnemyBehaviorTests ash_moth
    18/35/…/138 convention; leak tick 481, SapLevel 100−25=75, terminal
    inline wave → Victory park, never frozen/soft-locked);
    Soloist_GoldenData_BossFlagsPinned (12-arg pin
    EnemyStats(300, 25, 1.0f, "boss", false, 0, false, "", "", true, 60, 3);
    six MVP enemies IsBoss false / DeathCompost 0 / CorpseMembers 0);
    BossMovement_TargetedByGroundOrgans (Thorn [12,7] rng 4 targets soloist
    [12,4] — Chebyshev 3 ≤ 4; burrower ineligible + flying needs hits_air
    negatives pinned per decision 2).
  - CHURN tests/Bloomfall.Sim.Tests/EnemyStatsDataTests.cs soloist pins
    (was L84 + L119, now L86 + L122 after comment growth) → 12-arg boss pin;
    "plain stat-block until M6" comments updated.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~SoloistTests` → Build FAILED, 0 tests run.
- RED observed (compile-red — missing fields, exactly the predicted reason):
  - CS1729 'EnemyStats' does not contain a constructor that takes 12
    arguments: SoloistTests.cs(61), EnemyStatsDataTests.cs(86), (122).
  - CS1061 'EnemyStats' has no IsBoss / DeathCompost / CorpseMembers:
    SoloistTests.cs(172–174, 180–182).
  - Runtime RED facts confirmed by code read (suite can't build, so these
    are the post-compile failures GREEN must clear): BossMovement.NextTile
    throws NotSupportedException (MovementArchetypes.cs L72–76); MovementFor
    (Sim.cs L92–97) has no "boss" case → ground fallback; Targeting.cs L45
    excludes "boss" (untargetable without the one-line fix); data/enemies.json
    soloist still movement "ground", no death_compost/corpse_members keys
    (boss: true present but unconsumed).
- 8522 tension note: moot at RED (suite won't build). Expect hold after
  GREEN — soloist beelines dx=0 down the same north lane (identical march
  duration) and leaks at 7554+480=8035, before the terminal cinderling leak
  8522; Risk 1 Cycle-4 re-pin is the fallback if it doesn't.
- Provenance: subject-revision `af365c7 + 49b5d93f` (copied verbatim).
- next: cycle 1 green.

## 2026-12-24 — step 5 cycle 1 RED verified (orchestrator)
- done: RED artifacts verified against worklog + files: SoloistTests.cs new
  (4 tests), EnemyStatsDataTests pins churned to 12-arg boss block (L86/L122);
  orchestrator re-ran `dotnet build tests/Bloomfall.Sim.Tests` → Build FAILED
  with exactly the recorded CS1729/CS1061 missing-fields errors. RED valid.
- next: cycle 1 GREEN (sdlc-code-implementer).

## 2026-12-24 22:42 — step 5 cycle 1 GREEN (blocked on 1 test-fixture bug)
- done: cycle 1 implementation complete, 3/4 SoloistTests GREEN, full suite
  287/288 — BLOCKED on SoloistTests.BossMovement_BeelinesAxisRule_XWinsTies
  assert 2 (fixture bug in the RED-written test, invisible at RED because the
  suite couldn't compile).
- Files touched (src/** + data/** only):
  - src/Bloomfall.Sim/Pathing/MovementArchetypes.cs — BossMovement.NextTile =
    FlyingMovement math verbatim (axis rule, X wins ties, delta-zero current
    tile; ignores flow field + Blocked); doc cites ARCHITECTURE §3.3 +
    Appendix B arena rule.
  - src/Bloomfall.Sim/Core/Sim.cs — `BossArchetype` static + `"boss" =>` case
    in MovementFor.
  - src/Bloomfall.Sim/Entities/Enemy.cs — `Enemy.IsBoss` serializable bool
    (KnockedBack-immunity contract doc); EnemyStats trailing optionals
    `IsBoss=false, DeathCompost=0, CorpseMembers=0` appended AFTER existing
    trailing fields (12-arg pin order verified: Hp/Leak/Speed/Movement then
    SoilPoison/Armor/Steals/Primary/Secondary then IsBoss/DeathCompost/
    CorpseMembers).
  - src/Bloomfall.Sim/Run.cs — loader: `boss` bool (soil_poison pattern),
    `death_compost`/`corpse_members` ints with armor-style fail-fast
    (enemy_death_compost_invalid / enemy_corpse_members_invalid), passed into
    EnemyStats ctor.
  - src/Bloomfall.Sim/Combat/Targeting.cs — `Movement == "boss"` always
    eligible (ground-walker, Appendix B); burrower/flying negatives untouched.
  - data/enemies.json — soloist movement "ground"→"boss", + death_compost 60,
    + corpse_members 3 (boss: true stays), `$comment_m3a_004_tuning` line.
- Verify:
  - `dotnet test tests/Bloomfall.Sim.Tests --filter
    FullyQualifiedName~SoloistTests` → 3 passed / 1 failed (4 total).
    GREEN: Soloist_SpawnsDueZero_MarchesSealedLaneToHeartwood (spawn tick 1,
    crossings 61/…/481, leak 25 → SapLevel 75, Victory park),
    Soloist_GoldenData_BossFlagsPinned (12-arg pin + six non-boss negatives),
    BossMovement_TargetedByGroundOrgans (Thorn targets boss; burrower/
    flying-hits_air negatives).
    FAILED: BossMovement_BeelinesAxisRule_XWinsTies assert 2 —
    `Assert.Equal(Vec2i(0,4), NextTile(enemy, field, Vec2i(4,0)))` gives
    (1,0): fixture sets enemy.Tile = (0,0) once (SoloistTests.cs L75) and
    never reassigns before assert 2, so delta = (4,0) → X-dominant +X step.
    The test's own comment ("|Δy| 5 > |Δx| 4, Δy negative → −Y step"),
    impl-plan.md L153, and the dispatch fixture note all pin tile (0,5):
    delta (4,−5) → −Y step → (0,4). Test fix (RED re-dispatch): insert
    `enemy.Tile = new Vec2i(0, 5);` before assert 2 AND
    `enemy.Tile = new Vec2i(0, 0);` before assert 3 (delta-zero pin needs
    tile == goal; else tile (0,5)/goal (0,0) → delta (0,−5) → (0,4) ≠ (0,0)).
  - `dotnet test tests/Bloomfall.Sim.Tests` → 287 passed / 1 failed (288).
    8522 status: HOLDS — WaveScriptTests 5/5 green (soloist beelines dx=0
    down the north lane, leaks ~8035 before terminal cinderling 8522);
    EnemyStatsDataTests 12-arg churned pins green.
  - `dotnet build BLOOMFALL.sln` → 0 warnings / 0 errors.
  - `dotnet test tests/Bloomfall.Game.Tests` → 107/107;
    `dotnet test tests/Bloomfall.Tool.Tests` → 57/57.
- SyncData not run (dispatch: finish cycle owns it — data/enemies.json changed).
- Provenance: subject-revision `af365c7 + 49b5d93f` (copied verbatim).
- next: cycle 1 RED re-dispatch — fix SoloistTests.cs fixture (two tile
  reassignments above), re-confirm RED/GREEN, then cycle 2 RED.

## 2026-12-24 22:46 — step 5 cycle 1 RED ping-pong 1
- done: cycle 1 red fixture bug fixed (assertion-red, tests/Bloomfall.Sim.Tests/SoloistTests.cs).
- Fixture bug (GREEN report): BossMovement_BeelinesAxisRule_XWinsTies set
  enemy.Tile = (0,0) once and never reassigned, so assert 2 (tile (0,5) →
  goal (4,0), delta (4,−5), |Δy| 5 > |Δx| 4 → −Y step → (0,4)) actually saw
  delta (4,0) → X-dominant → (1,0) ≠ (0,4). Invisible at RED (suite couldn't
  compile); surfaced at GREEN.
- Fix (two inserted reassignments, orchestrator-verified):
  - Before assert 2: `enemy.Tile = new Vec2i(0, 5);` (comment updated to name
    tile (0,5), goal (4,0), delta (4,−5)).
  - Before assert 3 (delta-zero pin): `enemy.Tile = new Vec2i(0, 0);` —
    required because after assert 2 the tile is (0,5); delta-zero only holds
    when tile == goal.
  - Assert 4 tie pin (tile (4,4)) and the sealed-grid section untouched.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~SoloistTests` → 4/4 GREEN. Full suite `dotnet test
  tests/Bloomfall.Sim.Tests` → 288/288 GREEN (WaveScriptTests 8522 holds 5/5).
- Provenance: subject-revision `af365c7 + 49b5d93f` (copied verbatim).
- next: cycle 1 GREEN verify/close.

## 2026-12-24 — step 5 cycle 1 GREEN (split, ping-pong 1 resolved)
- done: cycle 1 green (split). Impl landed by GREEN worker (BossMovement axis
  math, MovementFor "boss" case, EnemyStats trailing optionals + Enemy.IsBoss,
  loader fail-fast keys, Targeting boss eligibility, enemies.json flip);
  fixture bug in BossMovement_BeelinesAxisRule_XWinsTies fixed by RED ping-pong
  1 (tile reassignments before asserts 2/3). Orchestrator re-ran: SoloistTests
  4/4, full Sim.Tests 288/288, WaveScriptTests 8522 holds. Build clean,
  Game.Tests 107/107, Tool.Tests 57/57 (GREEN worker).
- next: cycle 2 RED.

## 2026-12-24 22:59 — step 5 cycle 2 RED
- done: cycle 2 red (compile-red, tests/Bloomfall.Sim.Tests/SoloistTests.cs).
- Tests added (7, SoloistTests.cs Cycle-2 section, reusing cycle-1 fixtures +
  new harness helpers IsolatedGoldenSim/SpawnSoloistHarness/
  ResetSoloistModifiers (DreamTests D4 idiom: fraction 0, count 3, Enraged
  false)/PlacedSoloistBoss/PlacedThornOrganism):
  - Thresholds_Standard_FireOnceAt300_180_60 (AC 3/6): ThresholdHpPoints ==
    {300,180,60} + StartHp == 300 (fraction 0 → full HP, Risk-7); spawn tick 1
    at 300 HP → t0 fires on the spawn tick (spawn-before-CombatStep),
    RewritesFired 1 + CopiedOrganId "thorn" (thorn planted [12,7], Chebyshev 7
    > rng 4 → no organism shots interfere); Apply(120) → 180 fires t1,
    Apply(120) → 60 fires t2; 5 extra ticks at Hp ≤ 60 add no fires; Hp = 10
    burst still caps at 3.
  - Thresholds_BurstCross_200to50_FiresCrossedThresholdsOnce (AC 3): t0 fires
    at spawn (1), then one tick with Apply(100)+Apply(150) (300→200→50, no tick
    between) → single CombatStep pass fires t1 AND t2 → RewritesFired 3, no
    order dependence.
  - Thresholds_Enraged_Spawn120_Thresholds120_90_60_30_FourRewrites (AC 6):
    statics fraction 0.4/count 4/Enraged true (try/finally reset);
    StartHp == 120, ThresholdHpPoints == {120,90,60,30} integer math (catches
    the 0.3×300 = 89.99… trap — Hp exactly 90 must fire t1); spawn Hp 120 +
    t0 at spawn; Apply(30) chain 120→90→60→30 fires t1/t2/t3 → 4 rewrites;
    Hp = 10 caps at 4.
  - HighestDps_ThornWins_StatlessTiesScanOrder (AC 4/A.9): golden organs.json
    catalog; [thorn,lash] → thorn (12×1.0 > 0); [spit,hum] statless → "spit"
    (first slot, strict > tie); organisms [lash],[thorn] → "thorn" (cross-
    organism scan); no organisms → null.
  - Rewrite_FiresThornProjectileAtNearestOrganism (AC 5, decisions 5/9):
    hand-placed boss [12,4] Hp 200 (past 300 → damage-past-threshold path) +
    Mature thorn organism [12,6]; tick 1 → single projectile: TargetEnemyId 0
    (sentinel), Dmg 12 (raw, no fertility scaling — pins 12 NOT 15), Speed 10.0,
    OriginTile [12,4], TargetOrganTile [12,6].
  - Rewrite_NearestTie_FirstInListOrder (AC 5, decision 8): thorn [12,6] +
    spit [10,4] both Chebyshev 2 from soloist [12,4] → TargetOrganTile = first
    in list order ([12,6]); CopiedOrganId "thorn".
  - Rewrite_NoOrganisms_ProjectileFizzlesOnArrival (AC 5): no organisms →
    rewrite fires (RewritesFired 1, CopiedOrganId null), projectile with
    TargetOrganTile == soloist tile (distance 0); tick 2 → arrives + removed
    (fizzle): Projectiles empty, Hp 200 untouched, boss alive, no corpse piles.
- Verify: `dotnet test tests/Bloomfall.Sim.Tests --filter
  FullyQualifiedName~SoloistTests` → Build FAILED, 0 tests run.
- RED observed (compile-red — missing members, exactly the predicted reasons):
  - CS0234: namespace 'Bloomfall.Sim.Boss' does not exist (Boss/ holds only
    .gitkeep — Soloist.cs absent; Roslyn masks the cascade behind the failed
    using directive).
  - Code-read confirmation of the masked errors GREEN must clear:
    Enemy.cs has NO CopiedOrganId/RewritesFired (grep empty); Projectile.cs
    has NO TargetOrganTile (grep empty); spawn block (Sim.cs ~L988) does not
    set IsBoss or apply SoloistStartHpFraction; CombatStep has no boss
    threshold slot between (b) travel and (c) pile aging.
  - Rest of SoloistTests.cs parses clean (no syntax errors beyond CS0234).
- Provenance: subject-revision `af365c7 + 49b5d93f` (copied verbatim).
- next: cycle 2 green.

## 2026-12-24 — step 5 cycle 2 RED verified (orchestrator)
- done: RED artifacts verified: SoloistTests.cs now 11 tests (4 Cycle-1 +
  7 Cycle-2), worklog entry present; orchestrator re-ran build → Build FAILED
  CS0234 'Bloomfall.Sim.Boss' absent (Soloist.cs missing) — predicted reason.
  RED valid.
- next: cycle 2 GREEN (sdlc-code-implementer).

## 2026-12-24 — step 5 cycle 2 GREEN
- Files touched (src/Bloomfall.Sim only; no data/ changes — cycle pack "Data
  changes: none", no SyncData needed):
  - Boss/Soloist.cs (new): StartHp (fraction > 0 → (int)(fraction × maxHp +
    1e-9), else maxHp — Risk-7 reading documented), ThresholdHpPoints
    (standard {maxHp, maxHp×3/5, maxHp/5} integer math; Enraged startHp +
    step = startHp/count integer division → {120,90,60,30}; count≠3 standard
    evenly-spaced fallback documented), HighestDpsOrganId (list × slot scan,
    DPS = (Dmg ?? 0) × (Rate ?? 0), strict >, NegativeInfinity seed so an
    all-statless scan returns the first slotted organ; empty → null),
    NearestOrganismTile (min Chebyshev, strict < → first in list order).
    ZERO RNG, no transcendentals.
  - Entities/Enemy.cs: CopiedOrganId (string?) + RewritesFired (int) —
    serializable, ride RunState.Enemies wholesale.
  - Entities/Projectile.cs: TargetOrganTile (Vec2i) + copy-shot doc
    (TargetEnemyId == 0 sentinel, fizzle on arrival, GDD C.1).
  - Core/Sim.cs: spawn block sets IsBoss = stats.IsBoss and applies
    Soloist.StartHp for boss + fraction > 0; CombatStep travel step (b) gains
    the TargetEnemyId == 0 copy branch (arrives at Travelled ≥ Chebyshev(
    OriginTile, TargetOrganTile), fizzles — no damage); new slot (b2) between
    (b) and (c): per IsBoss enemy, fire loop from RewritesFired while
    Hp ≤ thresholds[i] (thresholds from EnemyStats base Hp), re-scan
    highest-DPS organ per fire, FireSoloistCopy (new private — mirrors
    FireProjectile pool/_nextProjectileId pattern; raw Dmg, no fertility
    scaling; Speed = projectile_speed; null organ → Dmg 0/Speed 0/target =
    soloist tile). RunModifiers statics accessed via the type name (CS0176
    fix — members are static, State.Modifiers is only a handle).
- Verify:
  - `dotnet test tests/Bloomfall.Sim.Tests --filter
    FullyQualifiedName~SoloistTests` → Passed 11/11 (4 Cycle-1 + 7 Cycle-2).
  - `dotnet test tests/Bloomfall.Sim.Tests` → Passed 295/295 (was 288, +7).
  - `dotnet build BLOOMFALL.sln` → 0 errors.
- Provenance: subject-revision `af365c7 + 49b5d93f` (copied verbatim).
- done: cycle 2 green (SoloistTests 11/11; Sim.Tests 295/295; build clean).
- next: cycle 3 RED.

## 2026-12-24 — step 5 cycle 2 GREEN verified (orchestrator)
- done: cycle 2 green (split). Orchestrator re-ran: SoloistTests 11/11,
  full Sim.Tests 295/295 (+7), Soloist.cs landed, worklog entry present.
- next: cycle 3 RED.

## 2026-12-24 — step 5 cycle 3 RED
- Tests added (tests/Bloomfall.Sim.Tests/SoloistTests.cs, +3 — class now 14 tests):
  - `SoloistDeath_Pays60Compost_GiantPileMembers3` — golden Run(seed 1234,
    dataRoot data/), wave 12 armed (Wave 12 + WaveActiveSinceTick = Tick +
    BeginWave via new `ArmWave12Golden()` helper); soloist spawns tick 1 at
    vent_north [12,0] (300 HP), Hp → 0, tick-2 death sweep: Compost delta
    EXACTLY +60 (delta pinned, not absolute), single CorpsePile at [12,0] with
    Members == 3 (direct corpse_members seed, not a Members-1 solo) and
    AgeSeconds == 0 (formed in step d, after step-c aging).
  - `NonBossDeath_SoloPileUnchanged_NoCompost` — regression pin: IsolatedGoldenSim,
    hand-placed stationary cinderling (Hp 0) → Members-1 solo pile at death tile
    via RecordCorpseDeath, Compost unchanged (DeathCompost 0).
  - `Wave12_SoloistAndEscortsDead_LandsVictory_NoSapReward` — golden Run wave 12,
    trickle zeroed; kill every enemy each tick (Hp → 0 + death sweep) through
    800 ticks (last escort due 750 spawns tick 750, dies tick 751): Phase
    Victory, Wave 12, LastRewardedWave == 12 (property exists — RunState L34),
    Sap.Amount unchanged (wave 12 absent from WaveSapRewards), SapLevel 100
    (no leaks).
- Verify:
  - `dotnet build BLOOMFALL.sln` → 0 errors (compile-clean).
  - `dotnet test tests/Bloomfall.Sim.Tests --filter
    FullyQualifiedName~SoloistTests` → Failed: 1, Passed: 13, Total: 14.
- RED kind: **assertion-red** — `SoloistDeath_Pays60Compost_GiantPileMembers3`
  fails at `Assert.Equal(60, sim.State.Compost.Amount - compostBefore)`:
  Expected 60, Actual 0 (no DeathCompost payout in the death sweep — the
  expected Cycle-3 RED reason). Members-3 pile assertion sits behind it (same
  sweep). The two pin tests pass now as predicted by the cycle pack:
  `NonBossDeath_SoloPileUnchanged_NoCompost` (regression pin, machinery
  untouched) and `Wave12_SoloistAndEscortsDead_LandsVictory_NoSapReward`
  (existing step-5b terminality — pin cycle, no code needed).
- Provenance: subject-revision `af365c7 + 49b5d93f` (copied verbatim).
- done: cycle 3 red (assertion-red, tests/Bloomfall.Sim.Tests/SoloistTests.cs).
- next: cycle 3 GREEN.

## 2026-12-24 — step 5 cycle 3 RED verified (orchestrator)
- done: RED artifacts verified: SoloistTests.cs now 14 tests (+3 Cycle-3),
  worklog entry present; orchestrator re-ran filter → Failed 1 / Passed 13 —
  SoloistDeath_Pays60Compost_GiantPileMembers3 fails at Compost delta
  Expected 60, Actual 0 (predicted reason). RED valid (assertion-red).
- next: cycle 3 GREEN (sdlc-code-implementer).

## 2026-12-24 — step 5 cycle 3 GREEN
- Files touched (src only; no data changes — death_compost 60 / corpse_members 3
  landed Cycle 1, confirmed present in data/enemies.json):
  - `src/Bloomfall.Sim/Core/Sim.cs` — Id-order death sweep (step d): per-dead-
    enemy `EnemyStats.TryGetValue` lookup; `DeathCompost > 0` →
    `State.Compost.Grant(DeathCompost)` BEFORE `ResolveDrops` (soloist +60);
    `CorpseMembers ≥ 3` → direct-seed
    `new CorpsePile { Tile = enemy.Tile, Members = stats.CorpseMembers, AgeSeconds = 0 }`
    (evaluator note 1 — bypasses the Members-1 solo record; formed in step (d)
    after the step (c) aging pass → begins aging next tick); else
    `RecordCorpseDeath(tile)` unchanged. Unknown type → null stats → solo path
    (runtime-safe, mirrors spawn/b2 skips). Zero new RNG draws; no transcendentals;
    piles ride the existing serializable CorpsePiles list.
- Pinned decisions honored: 10 (payout + pile seeding in the same per-dead-enemy
  branch, compost grant before ResolveDrops), 11 (Victory = existing step-5b, pin
  only, no code), 13 (giant pile gets the existing 45 s decay grant via untouched
  machinery — CorpseDecayTests green, no double-count with the immediate 60).
- Verify:
  - `dotnet test tests/Bloomfall.Sim.Tests --filter
    FullyQualifiedName~SoloistTests` → **Passed: 14, Failed: 0** (GREEN; was
    Failed 1 / Passed 13 at RED).
  - `dotnet test tests/Bloomfall.Sim.Tests` → **Passed: 298, Failed: 0**
    (295 + 3 Cycle-3 tests; CorpsePileTests / CorpseDecayTests / DropTests /
    WaveScriptTests 8522 Victory pin all green).
  - `dotnet build BLOOMFALL.sln` → 0 errors.
- Provenance: subject-revision `af365c7 + 49b5d93f` (copied verbatim).
- done: cycle 3 green (SoloistTests 14/14; Sim.Tests 298/298; build clean).
- next: cycle 4 RED.

## 2026-12-24 — step 5 cycle 3 GREEN verified (orchestrator)
- done: cycle 3 green (split). Orchestrator re-ran: SoloistTests 14/14,
  full Sim.Tests 298/298, worklog entry present. Death payout + giant pile
  landed in Sim.cs Id-order sweep; 8522 pin green.
- next: cycle 4 RED.

## 2026-12-24 — step 5 cycle 4 RED
- Tests added (tests/Bloomfall.Sim.Tests/SoloistTests.cs, +4 — class now 18
  tests; new Cycle-4 section with `SpawnRecord` record struct helper):
  - `SoloistFight_DrawsNoRng_StreamPositionsUnchanged` — AC 10 zero-draw pin:
    golden wave-12 arm → soloist spawns tick 1 (t0 fires on spawn tick,
    CopiedOrganId "thorn") → two damage bursts fire t1/t2 → death sweep
    (+60 Compost delta, Members-3 giant pile at [12,0]). All SIX RNG
    positions captured before and compared after — main `Rng.GetState()` +
    all five §3.14 streams (`RngStreams.StreamNames`: drops, wild-graft,
    rot-feed, nightmare-target, contagion) — bit-identical (zero draws; no
    `soloist-copy` stream exists; death sweep takes the first-kill path with
    no sample → zero drops draws).
  - `Determinism_TwoSoloistRuns_IdenticalStateHash` — AC 10 dual-run: two
    golden Runs (seed 1234, dataRoot data/), identical wave-12 fight script
    (arm tick 0 → spawn tick 1 → 120/120 damage bursts → death + payout,
    trickle zeroed on both): `RunCheckpoint.Hash(RunCheckpoint.CaptureJson)`
    equal AND byte-identical `JsonSerializer.Serialize(State)` (b2 threshold
    slot is pure integer math — DeterminismTests pattern).
  - `MidFightCheckpoint_BossState_RoundTripsBitIdentical` — AC 10 mid-fight
    capture: wave 12 armed, golden script stays armed + economy trickle
    untouched (Restore rehydrates BOTH from data via the fresh Run ctor —
    CheckpointTests.MakeCombatRun convention); tick 1: due-0 soloist spawns
    [12,0] at 300 HP, t0 fires, copy shot [12,0] → thorn [12,6] in flight
    (Travelled < Chebyshev 6). Capture → `Restore`: Serialize(State) byte
    equality at the capture point, boss fields (IsBoss/CopiedOrganId/
    RewritesFired 1/Hp 300) + projectile (TargetEnemyId 0 sentinel,
    TargetOrganTile) ride RunState.Enemies/Projectiles wholesale (no
    RunState property added — 19-property envelope pin untouched); dual-run
    continuation 40 ticks past the shot's arrival/fizzle (~tick 37): Tick +
    Serialize(State) + hashes identical (TrickleAccum rides the envelope).
  - `Wave12_EscortSquads_DuesCountsAndStatsPin` — AC 7 escort table pin:
    golden wave-12 arm at T = 0, drive 970 ticks collecting every spawn id
    (WaveScriptTests RecordSpawns pattern): EXACTLY 17 spawns — soloist at
    tick T+1 = 1 (due 0, vent_north [12,0], 300 HP / leak 25 / 1.0 t/s /
    movement "boss" / IsBoss) + two squads of 8 cinderlings at vent_east
    [23,8] spawning at ticks 300, 330, …, 510 and 540, 570, …, 750 (dues
    300/540, interval 30), every escort carrying the cinderling block
    (20 HP / leak 2 / 3.0 t/s / ground / non-boss). Harness sanity: all 17
    leak → SapLevel 100 − 25 − 16×2 = 43, Victory at wave-12 terminality
    (matches WaveScriptTests TerminalTick 8522 when armed at 7553), Wave 12,
    LastRewardedWave 12. Table data unchanged — pin only.
- Verify:
  - `dotnet build BLOOMFALL.sln` → Build succeeded, 0 warnings, 0 errors.
  - `dotnet test tests/Bloomfall.Sim.Tests --filter
    FullyQualifiedName~SoloistTests` → **Passed: 18, Failed: 0, Total: 18**.
  - `dotnet test tests/Bloomfall.Sim.Tests` → **Passed: 302, Failed: 0,
    Total: 302** (298 + 4 Cycle-4 tests; WaveScriptTests 8522 pin green).
- RED kind: **green-at-RED** (pin cycle, honest record) — all four new tests
  pass immediately: cycles 1–3 already landed the production machinery the
  tests pin (boss movement/spawn hook, b2 threshold slot + FireSoloistCopy
  zero-draw path, death payout, wave-12 table data with movement "boss" +
  death_compost 60 / corpse_members 3, checkpoint envelope serializing
  Enemy.IsBoss/CopiedOrganId/RewritesFired + Projectile.TargetOrganTile
  wholesale). No assertion failures to produce; no artificial failures
  introduced. The compile is clean (no compile-red). These tests lock the
  AC 7/10 surface against future regressions.
- Provenance: subject-revision `af365c7 + 49b5d93f` (copied verbatim).
- done: cycle 4 red (green-at-RED pin cycle,
  tests/Bloomfall.Sim.Tests/SoloistTests.cs — 18/18 SoloistTests,
  302/302 Sim.Tests, build clean).
- next: cycle 4 GREEN.

## 2026-12-24 — step 5 cycle 4 RED ping-pong 1
- Flake (orchestrator finding): `dotnet test tests/Bloomfall.Sim.Tests`
  re-runs gave **Failed 1 / Passed 301** intermittently — reproduced in 1 of
  4 full-suite runs; `Bloomfall.Sim.Tests.DreamTests.RunModifiers_Defaults`
  failed (~5 ms), other runs 302/302. The SoloistTests filter stayed 18/18.
  My green-at-RED report captured a single clean run and missed the race.
- Root cause (impl-plan Risk 3): `RunModifiers` members are STATIC
  (`src/Bloomfall.Sim/Waves/RunModifiers.cs`). My Cycle-2/4
  `Thresholds_Enraged_Spawn120_Thresholds120_90_60_30_FourRewrites` sets
  `SoloistStartHpFraction = 0.4` / `SoloistRewriteCount = 4` /
  `EnragedSoloist = true` (try/finally reset), but xunit CLASS-LEVEL
  parallelism runs `SoloistTests` concurrently with `DreamTests`, whose
  `RunModifiers_Defaults` asserts the D4 defaults (FeralCap 3 /
  SoloistRewriteCount 3 / SoloistSeedPayout 3, rest zero/false). DreamTests
  already lived with this exposure; the Enraged test widened the race window.
- Fix (Risk 3's documented fallback — targeted collection gate, NOT
  assembly-wide parallelism disable): gate both classes into ONE xunit
  collection so they run sequentially:
  - `tests/Bloomfall.Sim.Tests/SoloistTests.cs` — added
    `[Collection("RunModifiersStatics")]` above the class (+ gate comment).
  - `tests/Bloomfall.Sim.Tests/DreamTests.cs` — added
    `[Collection("RunModifiersStatics")]` above the class (+ gate comment).
  - No prior `[Collection]` idiom existed in the test project (grep: none),
    so this introduces the shared collection id; same-name collections are
    sequential under xunit's default class-level parallelism. Other classes
    still parallelize normally.
  - Kept the per-test try/finally reset discipline (belt and suspenders).
- Verify (one build, then `--no-build`):
  - `dotnet build BLOOMFALL.sln` → Build succeeded, 0 warnings, 0 errors.
  - `dotnet test tests/Bloomfall.Sim.Tests --filter
    FullyQualifiedName~SoloistTests --no-build` → **Passed: 18, Failed: 0**.
  - `dotnet test tests/Bloomfall.Sim.Tests --no-build` × **5 consecutive
    runs** → **302/302 Passed, 0 Failed, every run** (durations 340/355/514/
    310/300 ms); `RunModifiers_Defaults` never failed. Zero flakes across 5
    runs (orchestrator saw ~1-in-4 before the gate).
- Provenance: subject-revision `af365c7 + 49b5d93f` (copied verbatim).
- done: cycle 4 red-fix (RunModifiers static race gated via shared
  "RunModifiersStatics" collection; SoloistTests 18/18, Sim.Tests 302/302 ×5,
  build clean).
- next: cycle 4 GREEN.

## 2026-12-24 — step 5 cycle 4 RED ping-pong 1 verified (orchestrator)
- done: flake fix verified: [Collection("RunModifiersStatics")] on SoloistTests
  + DreamTests; orchestrator ran 3 more consecutive full suites → 302/302 each
  (8 consecutive clean runs total; pre-gate flake was ~1-in-4 on
  DreamTests.RunModifiers_Defaults). RED valid (green-at-RED pins + flake fix).
- next: cycle 4 GREEN (sdlc-code-implementer).

## 2026-12-24 — step 5 cycle 4 GREEN
- Files touched: **none** — pin cycle as planned ("Minimal
  implementation: none expected"); cycles 1–3 landed the machinery, all 4
  Cycle-4 pins pass against it unchanged (green-at-RED confirmed at GREEN).
- Zero-draw sanity check (AC 10 core, independent of the pin test):
  - `src/Bloomfall.Sim/Boss/Soloist.cs` (123 lines): grep `Rng|Streams|rng`
    → 0 hits; grep `Rng|Streams|rng|Random` → 0 hits (exit 1).
  - CombatStep b2 slot (`src/Bloomfall.Sim/Core/Sim.cs` lines 1356–1390):
    fire loop is integer-only — threshold order + `HighestDpsOrganId` scan +
    `NearestOrganismTile` are the deterministic tie-breaks; comment marks it
    "ZERO RNG". No stream access anywhere in the slot.
  - `FireSoloistCopy` (Sim.cs ~1565): projectile pool pop / `++_nextProjectileId`
    counter only, no Rng/Streams.
- Verify (one build, then `--no-build`):
  - `dotnet build BLOOMFALL.sln` → Build succeeded, 0 warnings, 0 errors.
  - `dotnet test tests/Bloomfall.Sim.Tests --filter
    FullyQualifiedName~SoloistTests --no-build` → **Passed: 18, Failed: 0**
    (all 4 Cycle-4 pins green: DrawsNoRng_StreamPositionsUnchanged,
    Determinism_TwoSoloistRuns_IdenticalStateHash,
    MidFightCheckpoint_BossState_RoundTripsBitIdentical,
    Wave12_EscortSquads_DuesCountsAndStatsPin).
  - `dotnet test tests/Bloomfall.Sim.Tests --no-build` × **2 consecutive
    runs** → **302/302 Passed, 0 Failed** both (durations 340/328 ms);
    RunModifiers statics race stays fixed via the shared
    `[Collection("RunModifiersStatics")]` gate (orchestrator: 8 consecutive
    clean runs total).
  - `dotnet test tests/Bloomfall.Game.Tests --no-build` → **107/107 Passed**.
  - `dotnet test tests/Bloomfall.Tool.Tests --no-build` → **57/57 Passed**.
- Provenance: subject-revision `af365c7 + 49b5d93f` (copied verbatim).
- done: cycle 4 green (split; zero production changes, SoloistTests 18/18,
  Sim.Tests 302/302 ×2, Game.Tests 107/107, Tool.Tests 57/57, build clean).
- next: cycle 5 finish.

## 2026-12-24 — step 5 cycle 4 GREEN verified (orchestrator)
- done: cycle 4 green (split). Orchestrator re-ran: SoloistTests 18/18,
  full Sim.Tests 302/302; zero src/data changes this cycle confirmed via git
  status (only cycles 1–3 churn present). Pin cycle complete.
- next: cycle 5 finish (sdlc-code-implementer, role finish).

## 2026-12-24 23:50 — step 5 cycle 5 finish
- done: full verification + impl-report.md.
- Verification (finish dispatch, in order):
  - `dotnet run --project tools/SyncData` → synced data/ →
    src/Bloomfall.Game/res/data.
  - `dotnet build BLOOMFALL.sln` → succeeded, 0 warnings, 0 errors.
  - `dotnet test tests/Bloomfall.Sim.Tests` → **302/302 passed, 0 failed**
    (first run — no flake; RunModifiersStatics collection gate holds).
  - `dotnet test tests/Bloomfall.Game.Tests` → **107/107 passed**.
  - `dotnet test tests/Bloomfall.Tool.Tests` → **57/57 passed**.
- Godot headless smoke gate (ACTIVE — diff touches data/ consumed by views):
  PASS. `dotnet build src/Bloomfall.Game` (Debug assembly) clean;
  `Godot --headless .` backgrounded, killed after 6 s (exit 143 = SIGTERM of
  the still-running engine, the expected timeout-kill semantics). Log:
  clean boot (`Bloomfall boot — run seeded, phase=Combat`), 5×
  `Bloomfall sim tick` (ticks 60–300), zero hits for SCRIPT ERROR /
  Invalid set index / null instance / Cannot instantiate C# script.
  Log: /private/var/folders/ff/4rmgy2h50x90mhjl10whsrf80000gn/T/opencode/godot-smoke-5.log.
- Report: PROGRESS/stories/M3a-004-soloist-minimal-boss/impl-report.md —
  provenance header verbatim: subject-revision `af365c7 + 49b5d93f`,
  HEAD sha af365c7, impl-plan.md sha256 first-8 49b5d93f. Includes per-cycle
  RED/GREEN table (C1–C4: ping-pongs C1 =1 fixture bug, C4 =1 statics race →
  [Collection("RunModifiersStatics")] gate), AC 1–10 criterion coverage
  (SoloistTests 18 tests + regression pins), deviations a–e, M6-001 deferrals.
- done: step 5 complete (5/5 cycles green; build + 302/302 + 107/107 +
  57/57 + Godot smoke PASS).
- next: step 6a via orchestrator.

## 2026-12-24 23:57 — step 6a (planner)
- done: test-plan.md written. 13 cases (TC-01..TC-13) covering all 10 ACs +
  regression blast radius. Mode split: 12 headless/scripted (dotnet test
  probes of the pure core + throwaway xunit probes dumping RunState JSON +
  Godot log greps), 1 GUI best-effort (TC-13 boot regression — no "see X" AC;
  boss visuals deferred M3a-005/M6–M7).
- Key case design:
  - TC-01 wave-12 scripted run: 17 spawns pinned (soloist T+1 [12,0] 300 HP
    boss/IsBoss; 2×8 cinderlings vent_east [23,8] dues 300/540 interval 30,
    cinderling stats) — AC 7 + AC 1 spawn.
  - TC-02 sealed-lane beeline: SealedGoldenGrid march [12,0]→[12,8], crossings
    61/…/481, leak 25 → SapLevel 75, never frozen/soft-locked + axis-rule unit
    pins (X-wins-ties, delta-zero).
  - TC-07 Enraged via statics route (fraction 0.4/count 4/Enraged true,
    try/finally reset): spawn 120 HP, thresholds {120,90,60,30}, 4 rewrites,
    Hp-exactly-90 float-trap pin. Reachability note: ChooseDream seam needs
    Tending + pending dream (not produced by direct wave-12 arm), statics are
    the scripted path.
  - TC-08 +60 Compost delta / Members-3 pile AgeSeconds 0 + non-boss regression;
    TC-09 full-clear Victory (no sap reward); TC-10 determinism ×3 (zero draws
    six RNG positions, dual-run hash identity, mid-fight checkpoint
    round-trip); TC-11 full suites ×3 (flake guard) + named pins (8522,
    19-property envelope, CorpsePile/Decay/Drop, EnemyStatsDataTests);
    TC-12 Godot headless smoke (data changed → gate ACTIVE, exit-143 semantics);
    TC-13 GUI boot best-effort (stale-assembly checklist; wave 1 only — soloist
    not on screen, no wave-skip input).
- Harness status recorded: BACKLOG-005 (--qa-script/--qa-screenshot/state dump)
  NOT landed — cases use current tooling explicitly (xunit probes + log greps);
  probe→harness migration noted.
- Provenance: dispatch subject-revision
  `af365c7 + 5f0bb18b + 49b5d93f + 557aa407` copied verbatim (subject =
  story-plan + impl-plan + impl-report in pipeline order).
- Branch state verified: sdlc/M3a-004-soloist-minimal-boss @ af365c7, cycles
  1–3 churn uncommitted — step 6b verifies the working tree as-is.
- next: step 6b (sdlc-manual-test execution).

## 2026-12-25 00:08 — step 6b (QA) — TC-01–TC-10 executed
- Env: branch sdlc/M3a-004-soloist-minimal-boss @ af365c7 (step-5 churn
  uncommitted, verified as-is). SyncData run confirmed; `dotnet build
  BLOOMFALL.sln` + `dotnet build src/Bloomfall.Game` → 0 warnings / 0 errors.
- done: TC-01 PASS — Wave12_EscortSquads_DuesCountsAndStatsPin green +
  throwaway probe QaProbeM3a004 dumped 17 spawns (soloist tick 1 [12,0]
  300 HP boss/IsBoss; 16 cinderlings [23,8] ticks 300–510 + 540–750 interval
  30, 20 HP/leak 2/3.0 t/s/ground/non-boss) → TC-01.spawn-log.txt +
  TC-01.state.json + TC-01.probe.log.
- done: TC-02 PASS — Soloist_SpawnsDueZero_MarchesSealedLaneToHeartwood +
  BossMovement_BeelinesAxisRule_XWinsTies green; probe march trace: crossings
  61/121/…/421 → [12,1]…[12,7], leak tick 481 → SapLevel 75, Victory, tile
  advances every tick (never frozen/soft-locked) → TC-02.trace.txt +
  TC-02.probe.log.
- done: TC-03 PASS — Soloist_GoldenData_BossFlagsPinned green; stat dump:
  soloist (300/25/1.0/boss/IsBoss/60/3), six MVP enemies IsBoss false /
  DeathCompost 0 / CorpseMembers 0 → TC-03.stats.txt + TC-03.probe.log.
- done: TC-04 PASS — Thresholds_Standard_FireOnceAt300_180_60 +
  Thresholds_BurstCross_200to50_FiresCrossedThresholdsOnce green (spawn-tick
  t0, cap 3, burst-cross order-independent) → TC-04.probe.log.
- done: TC-05 PASS — HighestDps_ThornWins_StatlessTiesScanOrder green (thorn
  12×1.0 wins; statless tie → first slot; cross-organism scan; empty → null)
  → TC-05.probe.log.
- done: TC-06 PASS — Rewrite_FiresThornProjectileAtNearestOrganism +
  Rewrite_NearestTie_FirstInListOrder +
  Rewrite_NoOrganisms_ProjectileFizzlesOnArrival green (sentinel TargetEnemyId
  0, Dmg 12 raw, Speed 10, fizzle no-damage) → TC-06.probe.log.
- done: TC-07 PASS — Thresholds_Enraged_Spawn120_Thresholds120_90_60_30_
  FourRewrites green via statics route (fraction 0.4/count 4/Enraged true,
  try/finally reset): spawn 120 HP, thresholds {120,90,60,30} integer math,
  Hp-exactly-90 float trap caught, 4 rewrites, cap 4 → TC-07.probe.log.
- done: TC-08 PASS — SoloistDeath_Pays60Compost_GiantPileMembers3 +
  NonBossDeath_SoloPileUnchanged_NoCompost green; probe dump: compost delta
  exactly +60, single Members-3 pile at [12,0] AgeSeconds 0; cinderling
  regression solo pile + no compost → TC-08.state.json + TC-08.probe.log.
- done: TC-09 PASS — Wave12_SoloistAndEscortsDead_LandsVictory_NoSapReward
  green; probe dump: Victory / Wave 12 / LastRewardedWave 12 / Sap 120→120
  unchanged (no wave-12 sap reward) / SapLevel 100 → TC-09.state.json +
  TC-09.probe.log.
- done: TC-10 PASS — SoloistFight_DrawsNoRng_StreamPositionsUnchanged +
  Determinism_TwoSoloistRuns_IdenticalStateHash +
  MidFightCheckpoint_BossState_RoundTripsBitIdentical green; probe dump:
  dual-run hashes identical (475e04fa…) + Serialize(State) byte-identical →
  TC-10.hash.txt + TC-10.probe.log.
- Probe file: tests/Bloomfall.Sim.Tests/QaProbeM3a004.cs (throwaway, 6 tests,
  all green — dumps to PROGRESS/shared/M3a-004-soloist-minimal-boss/evidence/).
- next: TC-11 (full suites ×3 + named pins).

## 2026-12-25 00:09 — step 6b (QA) — TC-11 executed
- done: TC-11 PASS — Sim.Tests 302/302 ×3 consecutive runs (probes excluded;
  raw suite 308 incl. 6 QA probe tests — deviation recorded), Game.Tests
  107/107, Tool.Tests 57/57. Named pins all green: WaveScriptTests 5/5 (8522
  terminality), CheckpointTests 11/11 incl. Capture_ProducesVersionedEnvelope,
  CorpsePileTests 7/7, CorpseDecayTests 21/21, DropTests 7/7, EnemyStatsDataTests
  5/5 (12-arg soloist pins), DreamTests 22/22 incl. RunModifiers_Defaults.
  Zero flakes across the ×3 (RunModifiersStatics gate holds).
- Evidence: TC-11.log.
- next: TC-12 (Godot headless smoke).

## 2026-12-25 00:11 — step 6b (QA) — TC-12 executed
- done: TC-12 PASS — Godot 4.8.stable.mono headless smoke (stale-assembly
  checklist done: SyncData + dotnet build BLOOMFALL.sln + src/Bloomfall.Game
  Debug clean): clean boot line (run seeded, phase=Combat), 5× sim tick lines
  (ticks 60–300), zero hits for SCRIPT ERROR / Invalid set index / null
  instance / Cannot instantiate C# script; kill exit 143 (SIGTERM of the
  healthy engine = expected timeout-kill semantics).
- Evidence: TC-12.log + TC-12.grep.txt.
- next: TC-13 (GUI boot, best-effort).

## 2026-12-25 00:13 — step 6b (QA) — TC-13 executed
- done: TC-13 PASS (GUI, best-effort satisfied fully — display available).
  Stale-assembly checklist: SyncData + dotnet build BLOOMFALL.sln +
  src/Bloomfall.Game (Debug) done before launch; direct binary launch loads
  the fresh Debug assembly (no editor in-memory state). Godot GUI run ~10 s:
  boot line (run seeded, phase=Combat), 5× sim tick lines, zero SCRIPT ERROR;
  window screenshot captured (4112×2658 — Bloomfall (Debug) window renders the
  grid view/organisms/HUD). Wave 1 only as planned — soloist never on screen
  (no wave-skip input; BACKLOG-005 territory), boss visuals deferred M3a-005/
  M6–M7. Kill exit 143 (expected timeout-kill).
- Evidence: TC-13.log + TC-13.window.png.
- done: all 13 cases executed, all PASS → test-report.md written, verdict PASS.
- next: step 7 (review/commit/PR) via orchestrator.

## 2026-12-25 09:02 — step 7 (review)
- done: review verdict APPROVED + commit + PR.
- Review: diff reviewed in full vs story-plan (10 ACs), impl-plan (decisions
  1–13), impl-report, test-report (PASS 13/13). No BLOCKER/MAJOR findings;
  1 MINOR (committed QA probe adds 6 tests → raw suite 308 vs 302 step-5
  record; documented deviation) + 3 NITs (redundant spawn-block fraction guard,
  unused mods parameter, missing trailing newline) listed in review.md.
  AGENTS.md boundaries verified: Sim zero Godot (Soloist.cs = Bloomfall.Sim.*
  only), numbers in data/enemies.json (movement boss / death_compost 60 /
  corpse_members 3), SyncData in sync (diff clean), zero RNG in b2 slot +
  FireSoloistCopy, boss state serializable on Enemy/Projectile wholesale.
  No .tscn changes (AC 4 eyeball N/A).
- Verification re-run: build 0W/0E; Sim.Tests 308/308; Game.Tests 107/107;
  Tool.Tests 57/57. Godot smoke not re-run (step 5 cycle 5 + TC-12 PASS,
  churn unchanged since; dispatch directive).
- Commit: 7f4e1d7 feat(sim): wave-12 soloist minimal boss — beeline,
  organ-copy rewrites, death payout (M3a-004-soloist-minimal-boss) — 48 files
  (src/, data/ + res/data synced copy, tests/, story dir, 23 evidence files,
  INDEX.md incl. unrelated M3a-007 intake row per dispatch). M3a-007 story.md
  left untracked (unrelated intake).
- PR: https://github.com/Dmytro-Kupchenko1/towers/pull/21 (base main).
- CI (best-effort, gh pr checks @ 09:02): build-test / data-sync / godot-boot
  all pending — not awaited; merge gate owns CI.
- review.md written (provenance subject-revision af365c7 + 49b5d93f +
  557aa407 + bea89019 copied verbatim).
- done: step 7 complete — APPROVED, commit 7f4e1d7, PR #21.
- next: none (step 7 complete).
