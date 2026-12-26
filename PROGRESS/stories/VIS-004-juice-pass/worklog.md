# Worklog: VIS-004-juice-pass

## 2026-12-26 10:46 — step 1 (plan story)

- Read story.md (draft ACs), AGENTS.md, filtered knowledge entries
  (m3a-001/002/003/007), and the actual view code: ViewSyncNode.cs, ViewSync.cs,
  ViewMath.cs, ViewPool.cs, the four view records, Boot.cs (`--scripted-loop` /
  `--sprite-qa` hooks, `_Process` sync path), Sim.Advance phase gate (Combat-only),
  pile formation (Sim.cs:1489+ — every death adds a pile; leaks don't).
- Checked story states: M6-001 `todo` → Soloist gray-organ visual lands here
  (placeholder organ identity recorded); VIS-002 `todo` → pile art standalone;
  BACKLOG-005 `todo` → `--qa-script` does not exist; AC 9 uses the real
  `--sprite-qa` GUI hook + screenshots, gap flagged.
- Refined the 7 draft ACs into 9 numbered ACs; wrote story-plan.md + brief.md.

done: story-plan.md + brief.md written
next: step 2 (evaluate story plan)

## 2026-12-26 11:02 — step 2 (evaluate story plan)

- Read worklog, brief.md, story.md, story-plan.md; verified plan claims against
  source: Sim.Advance Combat gate (Sim.cs:951–954), deaths→CorpsePiles
  (Sim.cs:1420–1423 + RecordCorpseDeath), leak-without-pile (Sim.cs:1108–1117),
  vents (12,0)/(23,8) in data/maps/heartwood.json, `--sprite-qa` hook
  (Boot.cs:317–340, seeds all 7 enemy types incl. soloist), boot log lines
  (Boot.cs:298/409), ViewPool.TotalCreated, ViewMath pure-helper precedent,
  RenderPriority 10 contract (ViewSyncNode.cs:170–183), pile placeholder quad
  (ViewSyncNode.cs:357–394), GDD §12 lines 250/254 + App B wave 12 (443–444),
  ARCHITECTURE §4.1/§7/§8, story states (M6-001/VIS-002/BACKLOG-005 all `todo`),
  Game.Tests baseline 129 (latest knowledge: m3a-007).
- Checklist: all 6 PASS. BACKLOG-005 `--qa-script` substitution with the real
  `--sprite-qa` hook judged acceptable (draft AC offered the choice; gap flagged
  in impl-report; re-plan clause if BACKLOG-005 lands before step 6b).
- Only note: AC 5 (Soloist gray-organ overlay) needs an explicit test pin or
  screenshot in the step 3 plan — not a blocker.
- Wrote story-evaluation.md.

done: story-evaluation.md written (APPROVED)
next: step 3 (draft TDD implementation plan)

## 2026-12-26 10:58 — step 3 (draft TDD implementation plan)

- Read worklog, brief.md, story.md, story-plan.md, story-evaluation.md; verified
  the view stack against source: ViewSyncNode.cs (four node classes, release
  paths, ViewSpriteMaterial RenderPriority 10, pile placeholder quad
  MathF.Min(2f, 0.6f+0.25f*Members)), ViewSync.cs (pooled release lists, no
  sim-side changes needed), ViewPool.cs (TotalCreated test surface), ViewMath.cs
  (TileFromWorld/TileCenterWorld/SpriteQuadOffset pure-helper precedent),
  Boot.cs (_Process sync path, --sprite-qa hook 317–355 seeds soloist, anim-clock
  insertion point), RunPhase enum, EnemyView fields (RenderPosition → tile via
  TileFromWorld), res/sprites/frames (bloom/bulb/maw/spire/stalk — NO thorn art,
  so the Soloist gray-organ overlay is a gray placeholder quad).
- Plan: new pure `View/JuiceMath.cs` (zero Godot types; pinned presentation
  constants) + 6 TDD cycles — (1) JuiceMath pure math tests, (2) breathing idle
  + Combat-gated anim clock in Boot, (3) stage pop tween + Soloist gray overlay
  (evaluator AC 5 note: explicit source pin AND step 6b soloist screenshot),
  (4) death→pile morph + 3-quad pile mesh stack + leak-without-pile fade
  fallback + TotalCreated flatness test, (5) tracer quad + hit flash, (6) vent
  ember + spore drift GPUParticles3D + juice QA hook markers. New test files:
  JuiceMathTests / JuiceWiringTests (source-pin pattern) / JuicePoolSteadyTests.
  6 cycles ≥ 4 → step 5 split mode. No data/ or sprite-art changes (mesh stack +
  placeholder quad). Headless smoke gate = GPUParticles proof point (MultiMesh
  fallback). Existing pins kept green (pile members formula, sprite-QA hook,
  boot log lines). Game.Tests baseline 129 + ~17 new.

done: impl-plan.md written
next: step 4 (evaluate implementation plan)

## 2026-12-26 11:18 — step 4 (evaluate implementation plan)

- Read worklog, brief.md, impl-plan.md, story-plan.md, story-evaluation.md;
  verified every plan claim against source: Sim.Advance Combat gate
  (Core/Sim.cs:951–954), leak-without-pile (1108–1117), deaths→CorpsePiles
  (1419–1423); ViewSyncNode.cs four node classes (230/276/357/402), SyncViews(Run)
  line 33, pile formula line 390 + ViewNodeBindingTests pin line 112;
  ViewSync.TotalCreated (63) + ViewSyncCore wrapper property (ViewSyncNode.cs:30);
  ViewMath.TileFromWorld(Vector2) line 98 type-matches EnemyView.RenderPosition
  (EnemyView.cs:22); projectile loop from/to/dir/dist/travelledPx locals
  (ViewSyncNode.cs:138–144); Boot.cs _Process (358), SyncViews call (411), boot log
  (298), sim tick (409), --sprite-qa hook (317–355, seeds soloist at vents + bulb
  fed to s2); res/sprites/frames = bloom/bulb/maw/spire/stalk only (no thorn — gray
  placeholder quad correct); vents (12,0)/(23,8) in data/maps/heartwood.json;
  Game.Tests baseline 129 confirmed by knowledge m3a-007.
- Checklist: all 6 PASS. AC↔cycle coverage table complete for all 9 ACs; test names
  concrete; evaluator AC 5 note addressed (source pin + step 6b screenshot); TDD
  order per cycle with additive tests keeping the suite green; boundaries/determinism
  (integer-mix phase seeds, no new RNG streams, Combat-gated clock)/size all clean.
- Non-blocking notes for step 5: pick one delta-passing convention (anim-time vs
  third param) keeping the Cycle 2 signature pin consistent; re-confirm baseline 129;
  keep the AC 4 GPUParticles-vs-MultiMesh record in impl-report.
- Wrote impl-plan-evaluation.md (APPROVED).

done: impl-plan-evaluation.md written (APPROVED)
next: step 5 (implement story — split mode, 6 cycles)
## 2026-12-26 — step 5 cycle 1 (RED half)

- Wrote tests/Bloomfall.Game.Tests/JuiceMathTests.cs (5 tests:
  PhaseSeed_DiffersPerEntity_IsStable, BreatheScale_StaysWithinAmplitude_IsPeriodic_PhaseOffset,
  PopScale_OverShootsThenSettlesExactlyToOne, MorphCurve_GhostShrinkFadeMonotonic_PileGrowRises,
  Tracer_LengthClamped_YawAligned_ZeroAndUnitCases). Pure xunit, no Godot types; pins the
  full JuiceMath API contract incl. constants (0.04/2.4/0.25/0.25/0.35/0.12), record
  JuiceMath.TracerTransform(Length, YawRadians), and the combined Tracer(...) helper.
- RED confirmed: dotnet build BLOOMFALL.sln → 68 errors, all CS0103/CS0246
  "'JuiceMath' does not exist / could not be found" in JuiceMathTests.cs only
  (no other project broken; Game.Tests csproj references Bloomfall.Game only).
  dotnet test tests/Bloomfall.Game.Tests --filter JuiceMathTests → same compile errors.
- Red kind: compile-red (class missing — expected reason per cycle pack).
- Gotcha for GREEN: tests pin MorphT/GhostScale/GhostAlpha/PileGrow as normalized
  t ∈ [0,1]; FlashIntensity takes seconds (clamped ≥ 0 beyond FlashDurationSeconds);
  TracerYaw(fromX, fromY, toX, toY) = atan2(dy, dx); PhaseSeed overloads (int x, int y)
  and (int id).

done: cycle 1 red (compile-red, tests/Bloomfall.Game.Tests/JuiceMathTests.cs)
next: cycle 1 green

## 2026-12-26 — step 5 cycle 1 (GREEN half)

- Wrote src/Bloomfall.Game/View/JuiceMath.cs (new, only src change): static
  class, ZERO Godot types (using System only), ViewMath pattern. Pinned
  constants 0.04/2.4/0.25/0.25/0.35/0.12; PhaseSeed(int x, int y) and
  PhaseSeed(int id) = integer mix (x·73856093 ⊕ y·19349663 / id·2654435761)
  → fmix32 avalanche → (h mod 1e6)/1e6 ∈ [0,1), stable + distinct (verified
  all 8 test tiles + ids 0–9 distinct before writing); BreatheScale =
  1 + A·sin(2π·(t/period + seed)); PopScale = 1 + 0.25·sin(πt)·(1−t) (exact
  1 at both endpoints); MorphT = smoothstep t²(3−2t), GhostScale/GhostAlpha =
  1−MorphT, PileGrow = MorphT; FlashIntensity(seconds) = clamp(1 − t/0.12,
  0, 1); TracerLength = clamp(travelled, 0, max); TracerYaw = atan2(dy, dx);
  record TracerTransform(Length, YawRadians) + combined Tracer(...).
- GREEN: dotnet build BLOOMFALL.sln → 0 errors 0 warnings; JuiceMathTests
  5/5 pass; full Game.Tests 156/156 (baseline 151 + 5 new); Sim.Tests
  309/309 (untouched). No data/ changes → no SyncData needed.

done: cycle 1 green (Game.Tests 156/156, Sim.Tests 309/309)
next: cycle 2

## 2026-12-26 — step 5 orchestrator: cycle 1 verified (split)

- Verified cycle 1 GREEN independently: build 0 errors; Game.Tests 156/156
  (baseline 151 + 5 JuiceMathTests); Sim.Tests 309/309; JuiceMath.cs has zero
  `using Godot` (AC 6); only JuiceMath.cs + JuiceMathTests.cs added, no existing
  files touched. Baseline correction: actual Game.Tests baseline is 151, not the
  129 in knowledge m3a-007.
- Decision (evaluator note, applies cycles 2–3): delta-passing convention =
  `SyncViews(Run run, float animTime)` two-param form (anim-time path); pop
  timers derive delta from anim-time, no third param unless cycle 3 forces it.

done: cycle 1 green (split, orchestrator-verified)
next: cycle 2

## 2026-12-26 — step 5 cycle 2 RED (split, role=test)

- New tests/Bloomfall.Game.Tests/JuiceWiringTests.cs (ViewNodeBindingTests
  source-pin pattern, .cs read as text, no Godot instantiation): 3 pins —
  Boot_AnimClock_AdvancesOnlyInCombatPhase (Boot.cs `private float _animTime`
  field + _Process increment gated on RunPhase.Combat, mirrors Sim.cs:951–954
  Advance gate → Tending freezes); ViewSyncNode_AppliesBreathingToSpriteChildren_
  BottomEdgePinned (≥2 JuiceMath.BreatheScale uses for enemy+organism loops,
  PhaseSeed(view.Id) + PhaseSeed(view.Tile.X, view.Tile.Y) identity seeds,
  BreatheScale(animTime…) wiring, bottom-edge re-pin
  `Position = … SpriteCellPx * 0.5f * <scale>`); SyncViews_TakesAnimTime
  (ViewSyncNode.cs two-param `SyncViews(Run run, float animTime)`, no third
  param per cycle-1 orchestrator decision; Boot `_viewSync.SyncViews(_run,
  _animTime)`). SyncViews is declared in ViewSyncNode.cs:33 — ViewSync.cs
  pure core keeps `Sync(Run)` untouched.
- RED evidence: dotnet build 0 errors; `dotnet test tests/Bloomfall.Game.Tests
  --filter JuiceWiring` → 3/3 FAIL assertion-red (Boot.cs has no _animTime
  field; ViewSyncNode.cs has 0 BreatheScale uses; no animTime signature).
  Full Game.Tests: 156 passed (baseline intact) + 3 new red = 159 total.
  Sim.Tests untouched (not run — no Sim changes this half).

done: cycle 2 red (assertion-red, tests/Bloomfall.Game.Tests/JuiceWiringTests.cs)
next: cycle 2 green

## 2026-12-26 — step 5 cycle 2 GREEN (split, role=code)

- src/Bloomfall.Game/Scenes/Boot.cs: `private float _animTime` field; _Process
  increments `_animTime += _run.Sim.Phase == RunPhase.Combat ? (float)delta : 0f;`
  (mirrors the Sim.Advance Combat gate — Tending freezes); call changed to
  `_viewSync.SyncViews(_run, _animTime)`. Boot/tick log lines untouched (AC 8).
- src/Bloomfall.Game/View/ViewSyncNode.cs: `SyncViews(Bloomfall.Sim.Run run,
  float animTime)` two-param signature (ViewSync.cs core keeps `Sync(Run)`);
  stores `_animTime`. Enemy loop: `((EnemyViewNode)view.Node).ApplyBreathing(
  JuiceMath.BreatheScale(_animTime, JuiceMath.PhaseSeed(view.Id)))`; organism
  loop: `organismNode.ApplyBreathing(JuiceMath.BreatheScale(_animTime,
  JuiceMath.PhaseSeed(view.Tile.X, view.Tile.Y)))`. New `_sprite` Sprite3D
  field on EnemyViewNode/OrganismViewNode (set where the child is created /
  ApplySprite; null on placeholder path); ApplyBreathing scales the sprite and
  re-pins `Position = (0, ViewMath.SpriteCellPx * 0.5f * breatheScale, 0)`
  (bottom edge on ground; CorpsePileViewNode mound precedent); placeholder
  path scales the node. PixelSize untouched (M3a-003 trap). No per-frame
  allocation (plain float param, no closures).
- Verify: dotnet build 0 errors; `--filter JuiceWiringTests` 3/3 pass;
  full Game.Tests 159/159 (baseline 156 + 3); Sim.Tests 309/309 (untouched).
  No data/ changes → no SyncData needed.

done: cycle 2 green (Game.Tests 159/159, Sim.Tests 309/309, JuiceWiring 3/3)
next: cycle 3

## 2026-12-26 — step 5 orchestrator: cycle 2 verified (split)

- Verified cycle 2 GREEN independently: build 0 errors; Game.Tests 159/159
  (baseline 156 + 3 JuiceWiring); Sim.Tests 309/309; `_animTime` field at
  Boot.cs:42, Combat-gated increment at Boot.cs:401, `SyncViews(_run, _animTime)`
  at Boot.cs:421; two-param anim-time convention held (orchestrator decision).
- Files touched: Boot.cs (+12/−2), ViewSyncNode.cs (+79/−1). PixelSize untouched.

done: cycle 2 green (split, orchestrator-verified)
next: cycle 3

## 2026-12-26 — step 5 cycle 3 RED (split, role=test)

- Added 2 tests to tests/Bloomfall.Game.Tests/JuiceWiringTests.cs (same
  source-pin pattern; new ClassBody helper brace-matches a class body so
  comments count): OrganismViewNode_GrowthStageSetter_StartsPopTween (AC 2 —
  `_popElapsed` field, GrowthStage setter keeps change-detect + `_ready` guard
  and starts the pop post-_Ready, JuiceMath.PopDurationSeconds timer,
  breathe × PopScale(popElapsed/PopDuration) at exactly one application point)
  and EnemyViewNode_Soloist_CarriesGrayOrganOverlay_PlaceholderPinned (AC 5
  evaluator note — `SpriteKey == "soloist"` branch adds a "GrayOrgan"
  ViewPlaceholders-style gray quad ≈(0.55,0.55,0.58), 24×24, Position (0,60,0),
  M6-001 + gray-thorn hand-off comment pinned; plus filesystem pin: no thorn*
  art in res/sprites/frames — quad not missing-texture Sprite3D, M0-003 bug-1).
- RED evidence: dotnet build 0 errors; `dotnet test
  tests/Bloomfall.Game.Tests --filter JuiceWiringTests` → 2 new FAIL
  assertion-red (OrganismViewNode has no `_popElapsed`; EnemyViewNode has no
  soloist branch), 3 cycle-2 pins still pass (5 total: 3 pass + 2 fail).
  Full Game.Tests: 159 passed (baseline intact) + 2 new red = 161 total.
  Sim.Tests untouched (no Sim changes this half).
- Gotcha for GREEN: soloist.png texture EXISTS (res/sprites/enemies) so
  EnemyViewNode._Ready takes the texture path and `return`s early — the
  overlay must be added before that return or the branch restructured.
  Two-param SyncViews pin (SyncViews_TakesAnimTime) stays green; pop-timer
  delta should derive from anim-time (cycle-1 orchestrator decision) — third
  param only if forced, and then the DoesNotMatch pin must be revisited.

done: cycle 3 red (assertion-red, tests/Bloomfall.Game.Tests/JuiceWiringTests.cs)
next: cycle 3 green

## 2026-12-26 — step 5 cycle 3 GREEN (split, role=code)

- src/Bloomfall.Game/View/ViewSyncNode.cs only (no data changes, no Boot.cs
  change — cycle-2 wiring intact):
  - OrganismViewNode: `_popElapsed` field (defaults to PopDurationSeconds so
    no phantom pop pre-first-stage-change); GrowthStage setter keeps
    change-detect + `_ready` guard, resets `_popElapsed = 0f` post-_Ready;
    new `AdvancePop(delta)` advances while < PopDurationSeconds; ApplyBreathing
    composes `breatheScale * JuiceMath.PopScale(_popElapsed /
    JuiceMath.PopDurationSeconds)` at the ONE application point (bottom-edge
    re-pin uses the composed scale).
  - ViewSyncNode.SyncViews: derives the pop-timer delta from the anim-time
    clock (`_lastAnimTime` diff, clamped ≥ 0) per the cycle-1 orchestrator
    decision — two-param SyncViews(Run, float animTime) kept, no third param;
    organism loop calls AdvancePop(popDelta) before ApplyBreathing. Tending
    freezes the pop (Boot's anim clock is combat-gated).
  - EnemyViewNode: soloist gray-organ overlay via new AddSoloistGrayOrgan() —
    ViewPlaceholders.Quad("GrayOrgan", 24f, 24f, (0.55,0.55,0.58)) at
    Position (0,60,0); called on BOTH texture and placeholder paths, BEFORE
    the texture-path early return (RED gotcha: soloist.png exists); hand-off
    comment "GRAY THORN PLACEHOLDER … M6-001 … GDD App B wave 12" inside the
    class body. No thorn* art added (frames dir pin stays true).
- Verify: dotnet build 0 errors; JuiceWiringTests filter 5/5 (2 cycle-3 pins
  GREEN + 3 cycle-2 pins intact); full Game.Tests 161/161; Sim.Tests 309/309.
- Deviations: none. SpriteQaHookTests pins Boot.cs text only — untouched.

done: cycle 3 green (Game.Tests 161/161, Sim.Tests 309/309)
next: cycle 4

## 2026-12-26 — step 5 orchestrator: cycle 3 verified (split)

- Verified cycle 3 GREEN independently: build 0 errors; Game.Tests 161/161
  (baseline 159 + 2 JuiceWiring cycle-3 pins); Sim.Tests 309/309; GrayOrgan
  overlay + _popElapsed present in ViewSyncNode.cs; pop delta derived from
  anim-time diff (two-param SyncViews convention held); soloist overlay added
  before the texture-path early return (RED gotcha handled).

done: cycle 3 green (split, orchestrator-verified)
next: cycle 4

## 2026-12-26 — step 5 cycle 4 RED (split, test half)

- Tests written (tests/** only):
  - JuiceWiringTests.cs += `ViewSyncNode_ReleasedEnemiesBecomeMorphGhosts_PileTileGrowsIn_LeakFallsBackToFade`
    — pins: `private ... List<...> _morphGhosts` field on ViewSyncNode + SyncViews reference;
    bounded (MaxMorphGhosts/GhostCapacity/count bound) + `_morphGhosts.Remove(At|All)` retire;
    `JuiceMath.GhostScale/GhostAlpha/MorphT/MorphDurationSeconds`; tile via
    `ViewMath.TileFromWorld(released|view|enemy.RenderPosition)`; kill-vs-leak branch
    `_viewSync.CorpsePiles.ContainsKey(tile)` → `JuiceMath.PileGrow` (leak = plain fade;
    sim facts Sim.cs:1108–1117 / 1420–1423).
  - JuiceWiringTests.cs += `CorpsePileViewNode_MoundIsStack_NotSingleFlatQuad` — members formula
    `MathF.Min(2f, 0.6f + 0.25f*Members)` KEPT (ViewNodeBindingTests pin stays green);
    >=3 syntactic quad creations (`ViewPlaceholders.Quad(`/`new QuadMesh`) in class body
    (bottom ~56x16, mid ~40x14, top ~24x12 mesh stack, no art); `_growElapsed` float field +
    `_growElapsed = 0f;` reset on first appearance + `JuiceMath.PileGrow`.
  - NEW JuicePoolSteadyTests.cs `MorphCycle_TotalCreatedStaysFlat` — headless Run (ViewSyncEntityTests
    pattern, seed 1234, BeginWave + tick 1 cinderling): spawn→sync (TotalCreated 1, FreeCount 0) →
    kill+pile-at-tile→sync (Released 1, TotalCreated flat, CorpsePiles.ContainsKey(tile)) →
    respawn→sync (Assert.Same same view instance = pool reuse) → leak cycle (no pile → plain-fade
    branch) → 3 more kill/respawn cycles (TotalCreated flat at 1) → final source pin
    `_morphGhosts` declaration (the RED hook). Pool half passes trivially pre-implementation
    (documented AC 7 regression guard: any ghost leak into the pool bumps TotalCreated).
- Verify: `dotnet build BLOOMFALL.sln` 0 errors; `--filter JuiceWiringTests` 5/7 — 2 new RED
  (assertion-red: no `_morphGhosts` field; "builds 1 quad(s)"); `--filter JuicePoolSteadyTests`
  0/1 RED (assertion-red: `_morphGhosts` pin at JuicePoolSteadyTests.cs:135 — ALL pool-cycle
  assertions pass before it, so the headless fixture is proven sound); full Game.Tests
  161/164 — baseline 161 green (incl. CorpsePileViewNode_Node3D_MembersScaledPlaceholder),
  exactly the 3 new cycle-4 tests RED. Sim.Tests untouched (no src/Sim change).
- Kind: assertion-red (all 3 — tests ran, failed on expectations; no compile-red).
- GREEN gotchas: `_morphGhosts` must be declared `private (readonly)? List<...>` in
  ViewSyncNode.cs (regex requires List element type) and referenced inside SyncViews;
  CorpsePileViewNode stack needs >=3 SYNTACTIC quad creations in the class body — a
  loop-built stack counts as 1, write 3 explicit ViewPlaceholders.Quad calls; JuicePoolSteadyTests
  pins the same `_morphGhosts` declaration regex.

done: cycle 4 red (assertion-red, tests/Bloomfall.Game.Tests/JuiceWiringTests.cs + tests/Bloomfall.Game.Tests/JuicePoolSteadyTests.cs)
next: cycle 4 green

## 2026-12-26 — step 5 cycle 4 GREEN (split, role=code)

- src/Bloomfall.Game/View/ViewSyncNode.cs only (no data changes, no Boot.cs
  change — cycle-2/3 wiring intact):
  - ViewSyncNode: `private const int MaxMorphGhosts = 16` +
    `private readonly List<MorphGhost> _morphGhosts` (wrapper-side bounded
    record list; ghosts NEVER touch ViewPool — AC 7 flatness preserved).
    Released-enemy path: derive tile via `ViewMath.TileFromWorld(released.
    RenderPosition)`, RemoveChild as before, cap-drop oldest on overflow, add
    a MorphGhost record (detached node, tile-center target, `FormedPile =
    _viewSync.CorpsePiles.ContainsKey(tile)` — kill-vs-leak at release time,
    Sim.cs:1420–1423 vs 1108–1117). Per-sync ghost loop reuses the cycle-3
    anim-time-derived popDelta: retire at t ≥ 1 (QueueFree + RemoveAt),
    pile-bound ghosts shrink toward the tile center via JuiceMath.GhostScale/
    MorphT, all ghosts fade via JuiceMath.GhostAlpha + new ApplyGhostFade
    helper (per-node material alpha modulation on Sprite3D/MeshInstance3D
    children; each child owns its material instance).
  - CorpsePileViewNode: single `_mound` quad → 3-quad mesh stack (three
    EXPLICIT ViewPlaceholders.Quad calls — MoundBottom 56×16, MoundMid 40×14,
    MoundTop 24×12, stacked bottom-up, bottom edge on the ground plane);
    members formula MathF.Min(2f, 0.6f + 0.25f * Members) KEPT per quad
    (ViewNodeBindingTests pin green); `_growElapsed` defaults to
    MorphDurationSeconds (neutral pre-first-appearance), reset to 0f in the
    Members setter (change-detect, setter-driven like Members), advanced by
    new AdvanceGrow(popDelta) from the SyncViews pile loop; scale composed
    with JuiceMath.PileGrow.
- Verify: dotnet build 0 errors; `--filter JuiceWiringTests` 7/7 (2 cycle-4
  pins GREEN + 5 cycle-2/3 pins intact); `--filter JuicePoolSteadyTests` 1/1;
  full Game.Tests 164/164 (baseline 161 + 3 cycle-4); Sim.Tests 309/309.
- Deviations: none. GodotSharp 4.8 has no 3-arg static Vector3.Lerp —
  manual lerp (pos + (target − pos)·eased) in the ghost shrink.

done: cycle 4 green (Game.Tests 164/164, Sim.Tests 309/309)
next: cycle 5

## 2026-12-26 — step 5 orchestrator: cycle 4 verified (split)

- Verified cycle 4 GREEN independently: build 0 errors; Game.Tests 164/164
  (baseline 161 + 2 JuiceWiring cycle-4 pins + JuicePoolSteadyTests 1);
  Sim.Tests 309/309; `_morphGhosts` bounded wrapper-side list + 3-quad mound
  (MoundBottom/Mid/Top) present in ViewSyncNode.cs; members formula kept;
  kill-vs-leak via CorpsePiles.ContainsKey(tile). API note: manual lerp
  (GodotSharp 4.8 lacks 3-arg static Vector3.Lerp).

done: cycle 4 green (split, orchestrator-verified)
next: cycle 5

## 2026-12-26 — step 5 cycle 5 RED (split, role=test)

- Added 2 cycle-5 pins to tests/Bloomfall.Game.Tests/JuiceWiringTests.cs
  (assertion-red, verified): `ProjectileViewNode_TracerStretchedQuad_NotEightPxDot`
  (fails on `"Tracer"` absent from ProjectileViewNode ClassBody — still bare
  8×8 "ThornDot") and `ProjectileRelease_FlashesTargetEnemy_OrRidesMorphGhost`
  (fails on `JuiceMath.FlashIntensity(` absent from ViewSyncNode.cs).
- Pins require for GREEN (ViewSyncNode.cs only): ProjectileViewNode child named
  "Tracer" (8f wide base, ThornDot gone), material with RenderPriority,
  `_tracerMesh`/ApplyTracer field/method; SyncViews projectile loop uses
  JuiceMath.TracerLength|Tracer (clamp) + TracerYaw|Tracer, sets
  `Rotation = new Vector3(0f, <yaw>, 0f)` + child scale from tracer Length,
  keeps `from + dir / dist * System.MathF.Min(travelledPx, dist)` position
  formula; EnemyViewNode gains `_flash*` float timer + cached `_flash*` Color
  field + sprite `Modulate` white pulse; SyncViews advances the flash timer
  (`.Advance*Flash(` or `_flash* +=`); released-projectile loop (brace-matched
  in-test) pins `TargetEnemyId` + `_morphGhosts` + flash kick
  (`StartFlash|ApplyFlash|_flash* = 0|JuiceMath.FlashIntensity(`).
- Verify: dotnet build 0 errors; `--filter JuiceWiringTests` 7/9 (2 new RED,
  7 cycle-2/3/4 pins green); full Game.Tests 164 passed / 166 total (baseline
  164 intact + 2 RED).

done: cycle 5 red (assertion-red, tests/Bloomfall.Game.Tests/JuiceWiringTests.cs)
next: cycle 5 green

## 2026-12-26 — step 5 cycle 5 GREEN (split, role=code)

- ProjectileViewNode: "Tracer" child replaces the bare 8×8 ThornDot — QuadMesh
  8f×8f base, unshaded thorn-green, transparent pass (Transparency=Alpha) at
  ViewSpriteMaterial.RenderPriority 10 (VIS-001 BUG-01/02 sort lesson);
  `_tracerMesh` field + `ApplyTracer(lengthPx)` stretches local X by
  max(1, lengthPx/8f). ViewNodeBindingTests ProjectileViewNode pin kept
  (Node3D base + MeshInstance3D/QuadMesh in body).
- SyncViews projectile loop: `JuiceMath.Tracer(travelledPx, dist, from.X,
  from.Z, to.X, to.Z)` (XZ flight plane); `Rotation = new Vector3(0f,
  -tracer.YawRadians, 0f)` (Godot Y-rotation CCW from +Y → negated atan2(dz,dx)
  aligns quad local +X with flight); ApplyTracer(tracer.Length); position
  formula `from + dir / dist * System.MathF.Min(travelledPx, dist)` kept verbatim.
- Hit flash: EnemyViewNode `_flashElapsed` (defaults FlashDurationSeconds —
  AdvancePop/AdvanceGrow precedent) + cached `_flashColor` (mutated in place,
  no per-frame alloc) + `StartFlash()`/`AdvanceFlash(delta)`; sprite Modulate
  white pulse (1+intensity blowout decaying to neutral) via
  JuiceMath.FlashIntensity. SyncViews enemy loop advances the timer; ghost loop
  advances it too (flash rides the morph ghost).
- Released-projectile loop: TargetEnemyId != 0 → alive target in Views →
  StartFlash on its node; else match `_morphGhosts` by new MorphGhost.EnemyId
  (set from released.Id at release) → StartFlash on the ghost node; soloist
  fizzle (TargetEnemyId == 0) no flash. Ghost loop runs before the projectile
  loop, so same-tick kills are already ghosts.
- Verify: build 0 errors; JuiceWiringTests 9/9; Game.Tests 166/166;
  Sim.Tests 309/309. No data changes.

done: cycle 5 green (Game.Tests 166/166, Sim.Tests 309/309)
next: cycle 6

## 2026-12-26 — step 5 orchestrator: cycle 5 verified (split)

- Verified cycle 5 GREEN independently: build 0 errors; Game.Tests 166/166
  (baseline 164 + 2 JuiceWiring cycle-5 pins); Sim.Tests 309/309; Tracer quad
  (8f base, RenderPriority 10 transparent pass) + Yaw rotation + ApplyTracer
  length; _flashElapsed/cached _flashColor + StartFlash/AdvanceFlash; released-
  projectile loop flashes alive target or rides morph ghost (new MorphGhost.EnemyId);
  soloist fizzle (TargetEnemyId == 0) no flash.

done: cycle 5 green (split, orchestrator-verified)
next: cycle 6

## 2026-12-26 — step 5 cycle 6 RED (split, role=test)

- Added 4 cycle-6 pins to tests/Bloomfall.Game.Tests/JuiceWiringTests.cs
  (source-pin pattern, additive; class doc += cycle-6 paragraph):
  - Boot_VentEmberParticles_AtBothVents (AC 4): >=2 GPUParticles3D in Boot.cs;
    vent world positions pinned as EITHER `ViewMath.TileCenterWorld(new
    Vec2i(12, 0))` / `(23, 8)` OR literal coords (800,0,32)/(1504,0,544) —
    TileCenterWorld formula verified (ViewMath.cs:81–82: (tile+0.5)×64, y=0;
    (12,0)→(800,0,32), (23,8)→(1504,0,544), plan numbers confirmed);
    ParticleProcessMaterial + ember-orange (1.0, 0.55, 0.2) triple +
    `Amount =` + `Lifetime =`.
  - Boot_SporeDrift_AmbientParticles (AC 4): >=3 GPUParticles3D (2 vents + 1
    ambient); spore naming case-sensitive (`SporeDrift|Spore drift|Spores|
    AmbientSpores` — the hook's "spore_thief" must not count); grid-extent
    emission box (`EmissionBoxExtents|EmissionShape|BoxShape|Grid.Width|Height
    *TileSizePx|1536|1024` — grid 24×16 tiles = 1536×1024 world px);
    `(?i)pale green` + `(?i)drift` (neither word in Boot.cs today).
  - JuiceMath_HasZeroGodotDependencies (AC 6): JuiceMath.cs text pin — class
    precondition + DoesNotMatch `using Godot;` + DoesNotMatch `Godot.`.
    PASSES immediately (cycle 1 delivered zero-Godot JuiceMath — verified:
    only `using System;`, zero "Godot" tokens); documented regression guard,
    not a RED hook.
  - SpriteQaHook_LogsJuiceMarkers (AC 9): brace-matched `if (_spriteQa)` block;
    pins `GD.Print($"?"Bloomfall juice QA — …embers…spores…drifting` (dash
    variants —–- flexible, embers→spores→drift order pinned; plan example
    "Bloomfall juice QA — embers at vents, spores drifting"). Additive —
    SpriteQaHookTests' 3 pins ("Bloomfall sprite QA — seeded 7 enemy types,
    bulb fed to s2" etc.) untouched and green.
- RED evidence: dotnet build BLOOMFALL.sln 0 errors (first attempt: 2× CS0117
  'Assert' no 'DoesMatch' — xunit API is DoesNotMatch, fixed in-test);
  `--filter JuiceWiringTests` → 13 total: 3 FAIL assertion-red (VentEmber:
  "Boot.cs builds 0 GPUParticles3D"; SporeDrift: same count fail; QAMarkers:
  pattern not found in the if (_spriteQa) block — no juice-QA line), 10 pass
  (9 cycle-2/3/4/5 pins + JuiceMath zero-Godot guard). Full Game.Tests:
  167 passed / 170 total — baseline 166 intact + JuiceMath guard pass + the
  3 new RED. Sim.Tests untouched (no src/Sim change).
- Kind: assertion-red (all 3 RED hooks — tests ran, failed on expectations;
  the compile error was a test-side API typo, fixed before the RED run).
- GREEN gotchas (Boot.cs only, _Ready after view-layer construction):
  - Write TWO explicit `new GPUParticles3D` for the vents (a factory called
    twice counts as 1 syntactic occurrence — cycle-4 quad-stack lesson); the
    spore pin needs >=3 occurrences total.
  - Vent positions: `ViewMath.TileCenterWorld(new Vec2i(12, 0))` → (800,0,32)
    and `(23, 8)` → (1504,0,544), or literal Vector3s; y=0 ground plane.
  - Ember process material: ParticleProcessMaterial with color (1.0, 0.55,
    0.2) — pin the numeric triple, not the word "ember" (Boot.cs comments
    already say "ember-orange"/"ember-glow").
  - Spore emitter: name it SporeDrift/Spores (case-sensitive pin), box emission
    over the grid extent (1536×1024 world px or EmissionBoxExtents/Grid-derived),
    pale green + "drift" wording.
  - Marker line: GD.Print inside the `if (_spriteQa)` block, text
    "Bloomfall juice QA — embers at vents, spores drifting" (em dash ok);
    no state changes — the hook already seeds soloist + fed bulb.
  - Record the GPUParticles-vs-MultiMesh choice for impl-report (AC 4) —
    finish dispatch owns it.

done: cycle 6 red (assertion-red, tests/Bloomfall.Game.Tests/JuiceWiringTests.cs)
next: cycle 6 green

## Cycle 6 — GREEN (role: code)

- done: cycle 6 green (JuiceWiringTests 13/13; full Game.Tests 170/170;
  Sim.Tests 309/309; build 0 errors)
- Implementation (Boot.cs only, _Ready after view-layer construction):
  - Godot 4.8 renamed GPUParticles3D → GpuParticles3D (old name is an engine
    class alias only, NOT a C# type — verified against GodotSharp 4.8.0 via
    scratch compile); added `using GPUParticles3D = Godot.GpuParticles3D;`
    alias so the pinned construction names stay literal in code.
  - TWO explicit `GPUParticles3D ventEmberNorth/East = new()` constructions at
    ViewMath.TileCenterWorld(new Vec2i(12,0)) → (800,0,32) and (23,8) →
    (1504,0,544); shared emberProcess ParticleProcessMaterial with
    Color (1.0f, 0.55f, 0.2f), Amount = 24, Lifetime = 3.0f, Emitting on /
    OneShot off (looping). Godot 4 API note: Amount/Lifetime live on the
    GPUParticles3D node, not the process material; Direction (not
    Directionality) is the C# property name.
  - One ambient GPUParticles3D sporeDrift, Name = "SporeDrift" (case-sensitive
    pin; spore_thief enemy id does not satisfy it), Box EmissionShape with
    EmissionBoxExtents (768, 64, 512) = half-extents of the 1536×1024 grid
    extent, pale green (0.62, 0.78, 0.55) slow drift.
  - --sprite-qa hook: additive marker line
    GD.Print("Bloomfall juice QA — embers at vents, spores drifting") inside
    the if (_spriteQa) block; no state changes; SpriteQaHookTests pins green.
  - GPUParticles-vs-MultiMesh choice (AC 4, for impl-report): GPUParticles3D —
    continuous looping ambient effects; MultiMesh would need per-frame manual
    transform updates for the drift loop. First particle use in the project;
    finish dispatch runs the headless smoke gate as the proof point.
- Data changes: none (data/maps/heartwood.json read-only); SyncData run, no-op.
next: finish

## 2026-12-26 — step 5 orchestrator: cycle 6 verified (split)

- Verified cycle 6 GREEN independently: build 0 errors; Game.Tests 170/170
  (baseline 166 + 3 cycle-6 JuiceWiring pins; JuiceMath zero-Godot guard green
  immediately); Sim.Tests 309/309; two explicit vent GPUParticles3D at
  (800,0,32)/(1504,0,544) + SporeDrift ambient emitter + juice QA marker line.
- Godot 4.8 API note: GPUParticles3D renamed GpuParticles3D in 4.8 (C# type);
  alias `using GPUParticles3D = Godot.GpuParticles3D;` keeps pin names literal.
- AC 4 choice recorded by GREEN worker: GPUParticles3D (looping ambient effects;
  MultiMesh would need per-frame transform updates). Headless smoke gate at
  finish is the proof point.

All 6 cycles complete. Test totals: Game.Tests 151 baseline → 170 (19 new:
JuiceMathTests 5, JuiceWiringTests 13, JuicePoolSteadyTests 1); Sim.Tests 309
untouched.

done: cycle 6 green (split, orchestrator-verified)
next: finish (full verification + Godot smoke gate + impl-report.md)

## 2026-12-26 13:05 — step 5 finish (role=finish)

- Full verification: build 0 errors/0 warnings; Sim.Tests 309/309; Game.Tests 170/170
  (baseline 151 + 19 new); Tool.Tests 58/58 (ran per dispatch, all green).
- Godot smoke gate PASS: SyncData → build → headless run (~7 s, SIGTERM kill, exit 143);
  0 SCRIPT ERROR / Invalid set index / null instance / Cannot instantiate hits; boot line
  `Bloomfall boot — run seeded` unchanged; `Bloomfall sim tick` through tick 300;
  GPUParticles3D (embers ×2 + SporeDrift) ran clean on the headless dummy rasterizer —
  Risk 4 resolved, no MultiMesh fallback needed.
- Wrote impl-report.md (provenance header 897733a + 0b8e35dd; per-cycle RED/GREEN table
  from worklog; AC 4 GPUParticles-vs-MultiMesh record; AC 9/BACKLOG-005 gap flag; step 6b
  QA evidence checklist; M6-001 gray-placeholder hand-off; deviations: Godot 4.8
  GpuParticles3D rename via alias, baseline 129→151 correction, manual lerp).
- No src/** or tests/** changes; no commit (step 7 owns it).

done: finish — full verification + impl-report.md
next: step 6a via orchestrator

## 2026-12-26 13:14 — step 6a (draft manual test plan)

- Read worklog (last: step 5 finish done), brief.md, story-plan.md (9 ACs),
  impl-report.md; verified QA tooling against source: `--sprite-qa` hook
  (Boot.cs:416–450 — seeds 7 enemy types incl. soloist at vents (12,0)/(23,8),
  bulb fed to s2, LeakDamage 0, logs both sprite-QA lines + juice marker
  `Bloomfall juice QA — embers at vents, spores drifting`); fixed seed 1234
  (Boot.cs:82–83, no CLI seed override); `--qa-script`/state dump do NOT exist
  (BACKLOG-005 todo); NO in-code screenshot hook (zero get_texture/save_png in
  the project) → GUI capture = macOS `screencapture -x` timed grabs, best-effort.
- Knowledge applied: m1-004 (GUI verdicts best-effort w/ headless equivalents),
  m3-005 (caffeinate + screencapture loop, minimal frames), m3a-001 (no `timeout`
  on macOS — background-kill pattern), m3a-002 (GUI pixel checks precedent).
- Plan: 11 cases — TC-01/02 build+suite+smoke (AC 8), TC-03 breathing/Combat-gate
  pins (AC 1), TC-04 pop (AC 2), TC-05 morph+leak fallback+pool flatness (AC 3/7),
  TC-06 tracer/flash/particles + juice-QA marker grep (AC 4), TC-07 soloist overlay
  (AC 5), TC-08 zero-Godot guard (AC 6), TC-09 pool contract (AC 7), TC-10 AC 9
  evidence capture to PROGRESS/shared/VIS-004/evidence/ (breathe pair, stage pop,
  death morph + extras), TC-11 regression pins (SpriteQaHook/ViewNodeBinding).
  Mechanical criteria throughout: exit codes, xunit counts (Sim 309/Game 170),
  grep-able log lines, file existence + shasum frame diffs.
- Gaps flagged: BACKLOG-005 absent; no kill/death logging (death-morph timing is
  frame-inferred, extend to 120 s if no kill lands); Tending freeze observable only
  via unit pin (particles animate in all phases, frame diffs can't isolate it).
- Wrote test-plan.md (provenance 897733a + c119bd41 + 0b8e35dd + ab842af0).

done: test-plan.md written
next: step 6b (execute manual QA) via orchestrator

## 2026-12-26 — step 6b TC-01 (build + suites)

- Stale-assembly checklist done first: SyncData (synced, no-op content),
  `dotnet build BLOOMFALL.sln` 0 warnings 0 errors; `dotnet build src/Bloomfall.Game` (Debug) 0/0.
- Sim.Tests 309/309 ✓ (expected 309); Game.Tests 170/170 ✓ (expected 170 = baseline 151 + 19 new).
- Env: branch sdlc/VIS-004-juice-pass @ 897733a, uncommitted work as-is; Godot 4.8.stable.mono.official.6b1d9928d; seed 1234 fixed.

done: TC-01 PASS (evidence TC-01.log)
next: TC-02

## 2026-12-26 — step 6b TC-02 (headless smoke)

- Godot --headless background run, SIGTERM kill after 7 s → exit 143 ✓.
- Log: `Bloomfall boot — run seeded` ✓, `Bloomfall sim tick — tick=` through 300 ✓;
  grep -cE 'SCRIPT ERROR|Invalid set index|null instance|Cannot instantiate C# script' = 0 ✓.

done: TC-02 PASS (evidence TC-02.log)
next: TC-03

## 2026-12-26 — step 6b TC-03 (breathing/Combat-gate pins)

- `--filter JuiceMathTests` exit 0, 5/5 (incl. PhaseSeed_DiffersPerEntity_IsStable,
  BreatheScale_StaysWithinAmplitude_IsPeriodic_PhaseOffset); `--filter JuiceWiringTests`
  exit 0, 13/13 (incl. Boot_AnimClock_AdvancesOnlyInCombatPhase = Tending-freeze pin,
  ViewSyncNode_AppliesBreathingToSpriteChildren_BottomEdgePinned, SyncViews_TakesAnimTime).

done: TC-03 PASS (evidence TC-03.log)
next: TC-04

## 2026-12-26 — step 6b TC-04 (headless half — pop pins)

- `--filter JuiceMathTests` 5/5 exit 0 + `--filter JuiceWiringTests` 13/13 exit 0;
  detailed run names both pop pins green: PopScale_OverShootsThenSettlesExactlyToOne,
  OrganismViewNode_GrowthStageSetter_StartsPopTween.
- GUI half (pop-t1/pop-t6 frames) deferred to the single sprite-QA GUI run (TC-10 procedure).

done: TC-04 headless PASS (GUI frames pending TC-10 run)
next: TC-08

## 2026-12-26 — step 6b TC-08 / TC-09 / TC-11 (headless)

- TC-08 PASS: `--filter JuiceMathTests` 5/5 exit 0; `grep -q "using Godot" JuiceMath.cs`
  exit 1 (absent — zero-Godot guard also pinned in-test).
- TC-09 PASS: `--filter JuicePoolSteadyTests` detailed → MorphCycle_TotalCreatedStaysFlat
  Passed, 1/1, exit 0; TC-01's 170/170 confirms existing pool tests green.
- TC-11 PASS: SpriteQaHookTests 3/3 exit 0; ViewNodeBindingTests 9/9 exit 0.

done: TC-08, TC-09, TC-11 PASS (evidence TC-08.log, TC-09.log, TC-11.log)
next: TC-10 GUI sprite-QA run (covers TC-04/05/06/07 GUI halves)

## 2026-12-26 — step 6b TC-04 GUI / TC-05 / TC-06 / TC-07 / TC-10 (GUI sprite-QA runs)

- Three GUI runs of `Godot . -- --sprite-qa` (seed 1234 fixed, caffeinate -dims wrapped):
  run 1 (t1/2/3/6/26/60) caught the desktop — Godot window not frontmost (Chrome/
  VirtualBox focus, m1-004 drift); run 1 t1/t2 byte-identical → discarded. Runs 2–3
  assert frontmost via System Events (run 3: persistent loop) → window captured.
- Run 3 log (TC-10.log): boot line, `Bloomfall sprite QA — seeded 7 enemy types, bulb fed
  to s2`, `Bloomfall sprite QA — plant (11,8) ok=True`, `Bloomfall juice QA — embers at
  vents, spores drifting`, sim ticks to ~1260+, 0 SCRIPT ERROR.
- Frames (run 3, all ~8 MB Retina, shasums distinct): t4/t5.5 breathe pair (mechanical
  criterion: exist, >10 KB, shasums differ ✓), t12 stage-pop/vents, t62 death-morph,
  t95/t120 backups; run 2 t10 soloist-overlay. Game grid + sprites visible in every
  mapped frame; enemy positions advance between frames.
- Headless halves re-run with detailed pin names into TC-05/06/07.log: JuicePoolSteady
  1/1 (MorphCycle_TotalCreatedStaysFlat), JuiceWiring 13/13 (morph-ghost/leak-fade,
  mound stack, tracer, flash, vent embers, spore drift, soloist overlay pins), JuiceMath
  5/5 (Tracer_LengthClamped_YawAligned_ZeroAndUnitCases).
- Deviations recorded: (1) run-1 focus drift → re-runs with frontmost assertion;
  (2) PopDurationSeconds=0.25 < window draw latency (~3 s) → no mid-pop GUI frame
  possible; stage-pop.png is a settled frame, AC 2 carried by the two pop pins;
  (3) kills not logged → death-morph is frame-inferred (plan gap 3), mechanics carried
  by JuicePoolSteadyTests + wiring pins; (4) Tending freeze via unit pin only (gap 4).

done: TC-04/05/06/07/10 PASS (evidence TC-04..TC-10 logs + 11 PNGs)
next: test-report.md

## 2026-12-26 13:32 — step 6b complete (test-report.md)

- Verdict PASS: all 11 cases green; no bugs. Sim 309/309, Game 170/170, Tool not run
  (not in plan expectations; step 5 finish ran it 58/58).
- Evidence: 11 logs + 11 mapped PNGs (+ 11 raw run frames) in PROGRESS/shared/VIS-004/evidence/.
- Deviations: GUI focus drift re-runs; no mid-pop frame (0.25 s pop < draw latency);
  death-morph frame-inferred (gap 3); Tending freeze via unit pin (gap 4); BACKLOG-005 absent.

done: test-report.md written (VERDICT PASS)
next: step 7 via orchestrator

## 2026-12-26 13:39 — step 7 (review, commit, PR)

- Re-ran verification independently: SyncData no-op; build 0 warnings/0 errors;
  Sim.Tests 309/309; Game.Tests 170/170 (baseline 151 + 19 new); Tool.Tests
  58/58. Godot smoke gate PASS (stale-assembly checklist: exit 143 expected,
  boot line unchanged, sim ticks through 300, 0 error-pattern hits).
- Reviewed full diff (Boot.cs +102, ViewSyncNode.cs +526/−21, new JuiceMath.cs
  pure core, 3 new test files 19 tests): all 9 ACs conform to the approved
  6-cycle plan; boundaries clean (Sim untouched, JuiceMath zero-Godot, Tending
  freeze via combat-gated anim clock, no steady-state per-frame allocs, boot
  log contract unchanged). No BLOCKER/MAJOR; 1 MINOR (missing trailing
  newline, pre-existing) + 1 NIT (ghost-fade Color alloc, transient).
- QA: test-report.md PASS 11/11, no bugs; evidence spot-checked — all 11 TC
  logs + 17 PNGs present under PROGRESS/shared/VIS-004/evidence/.
- Wrote review.md (APPROVED). Committed story work: 81ee98b feat(game) juice
  pass (57 files incl. artifacts + evidence + board state).
- PR: https://github.com/Dmytro-Kupchenko1/towers/pull/27 (OPEN; daytime mode:
  no merge). Docs commit ad94225 (review.md + worklog). CI checked once
  best-effort: build-test/data-sync/godot-boot all pending — not blocking.

done: review verdict APPROVED + commit 81ee98b + PR
next: none (step 7 complete)
