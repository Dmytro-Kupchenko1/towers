---
story-key: VIS-004-juice-pass
step: 3
subject: PROGRESS/stories/VIS-004-juice-pass/story.md + PROGRESS/stories/VIS-004-juice-pass/story-plan.md + PROGRESS/stories/VIS-004-juice-pass/story-evaluation.md
subject-revision: 897733a + d9558312 + c119bd41 + 63fd4ffe
produced-at: 2026-12-26 10:58
---

# Implementation Plan: VIS-004-juice-pass

M7 juice pass — pure view-layer animation over the ViewSync/ViewSyncNode stack.
Sim core untouched; all juice reads `RunState`/view state only. 6 TDD cycles
(≥4 → step 5 runs split mode: sdlc-test-implementer RED / sdlc-code-implementer
GREEN, finish dispatch for full verification + Godot smoke gate).

Design spine: one new pure helper `src/Bloomfall.Game/View/JuiceMath.cs`
(ViewMath pattern — static class, **zero Godot types**, presentation constants
only), thin scene-tree wiring in `ViewSyncNode.cs` node classes + `Boot.cs`
(anim clock, GPUParticles3D, `--sprite-qa` juice markers). All wiring proven by
source pins in a new `tests/Bloomfall.Game.Tests/JuiceWiringTests.cs`
(ViewNodeBindingTests/SpriteQaHookTests pattern — no Godot instantiation).

## Criterion → test map

| AC | Tests (all headless, `tests/Bloomfall.Game.Tests`) |
|----|----------------------------------------------------|
| 1. Breathing idle, Combat-only clock | `JuiceMathTests.BreatheScale_StaysWithinAmplitude_IsPeriodic_PhaseOffset`; `JuiceWiringTests.Boot_AnimClock_AdvancesOnlyInCombatPhase`; `JuiceWiringTests.ViewSyncNode_AppliesBreathingToSpriteChildren_BottomEdgePinned` |
| 2. Stage swap pop | `JuiceMathTests.PopScale_OverShootsThenSettlesExactlyToOne`; `JuiceWiringTests.OrganismViewNode_GrowthStageSetter_StartsPopTween` |
| 3. Death → pile morph (+ leak fallback) | `JuiceMathTests.MorphCurve_GhostShrinkFadeMonotonic_PileGrowRises`; `JuiceWiringTests.ViewSyncNode_ReleasedEnemiesBecomeMorphGhosts_PileTileGrowsIn_LeakFallsBackToFade`; `JuiceWiringTests.CorpsePileViewNode_MoundIsStack_NotSingleFlatQuad`; `JuicePoolSteadyTests.MorphCycle_TotalCreatedStaysFlat` |
| 4. Tracer / hit flash / vent embers / spore drift | `JuiceMathTests.Tracer_LengthClamped_YawAligned_ZeroAndUnitCases`; `JuiceWiringTests.ProjectileViewNode_TracerStretchedQuad_NotEightPxDot`; `JuiceWiringTests.ProjectileRelease_FlashesTargetEnemy_OrRidesMorphGhost`; `JuiceWiringTests.Boot_VentEmberParticles_AtBothVents`; `JuiceWiringTests.Boot_SporeDrift_AmbientParticles`; headless smoke gate (GPUParticles proof point, finish dispatch) |
| 5. Soloist gray-organ overlay | `JuiceWiringTests.EnemyViewNode_Soloist_CarriesGrayOrganOverlay_PlaceholderPinned` (**evaluator note — explicit pin**; plus step 6b `--sprite-qa` screenshot `soloist-overlay.png` — the hook already seeds a soloist at the vents, Boot.cs:325–355) |
| 6. Pure-core testability | all `JuiceMathTests`; `JuiceWiringTests.JuiceMath_HasZeroGodotDependencies` (source pin: no `using Godot` in JuiceMath.cs) |
| 7. No steady-state allocs | `JuicePoolSteadyTests.MorphCycle_TotalCreatedStaysFlat`; existing `ViewPoolTests`/`ViewSyncTests`/`ViewSyncEntityTests` stay green |
| 8. Build/test/log contract | `dotnet build BLOOMFALL.sln` 0 errors; both suites green (Game.Tests baseline 129 + new); boot log lines unchanged (existing pins untouched); headless smoke zero SCRIPT ERROR |
| 9. QA evidence | step 6b GUI run (not a test cycle): `JuiceWiringTests.SpriteQaHook_LogsJuiceMarkers` pins the grep-able hook markers step 6b uses; screenshots → `PROGRESS/shared/VIS-004/evidence/` |

## TDD cycles

### Cycle 1: JuiceMath pure helper (AC 6 + math for ACs 1–4)

- [ ] **Failing test:** new `tests/Bloomfall.Game.Tests/JuiceMathTests.cs`
  (`using Bloomfall.Game.View;`, pure xunit — no Godot types):
  - `PhaseSeed_DiffersPerEntity_IsStable`: `JuiceMath.PhaseSeed(x, y)` /
    `PhaseSeed(id)` deterministic, differs for distinct entities (no unison
    pulsing possible), same input → same seed, range [0, 1).
  - `BreatheScale_StaysWithinAmplitude_IsPeriodic_PhaseOffset`:
    `JuiceMath.BreatheScale(animTime, phaseSeed)` ∈ [1−A, 1+A]
    (A = `BreatheAmplitude` pinned constant), period = `BreathePeriodSeconds`,
    two different phase seeds give different scales at the same time.
  - `PopScale_OverShootsThenSettlesExactlyToOne`: `PopScale(0) == 1`,
    max over t∈(0,1) > 1 + 0.05 (overshoot), `PopScale(1) == 1` exactly.
  - `MorphCurve_GhostShrinkFadeMonotonic_PileGrowRises`: `MorphT(t)` monotonic
    0→1; `GhostScale`/`GhostAlpha` monotonic non-increasing 1→0;
    `PileGrow(t)` monotonic 0→1; `FlashIntensity` 1→0 over `FlashDurationSeconds`.
  - `Tracer_LengthClamped_YawAligned_ZeroAndUnitCases`: `TracerLength(travelled, max)`
    clamps to [0, max] (zero-distance → 0); `TracerYaw(from, to)` = atan2 of the
    flight direction (unit-length case pins the angle; returns a pure record
    `TracerTransform(float Length, float YawRadians)`).
- [ ] **Minimal implementation:** new `src/Bloomfall.Game/View/JuiceMath.cs` —
  static class, zero Godot types (plain floats + one small record), pinned
  presentation constants: `BreatheAmplitude = 0.04f`, `BreathePeriodSeconds = 2.4f`,
  `PopDurationSeconds = 0.25f`, `PopOvershoot = 0.25f`, `MorphDurationSeconds = 0.35f`,
  `FlashDurationSeconds = 0.12f`. `BreatheScale = 1 + A·sin(2π·(t/period + seed))`;
  `PopScale(t) = 1 + PopOvershoot·sin(π·t)·(1 − t)` (overshoots, settles to exactly 1);
  `MorphT` smoothstep-ish monotonic; phase seed = integer mix of tile coords / enemy id
  (no `System.Random`, no new RNG streams).
- [ ] **Data changes:** none.
- [ ] **Verify:** `dotnet build BLOOMFALL.sln` (compiles);
  `dotnet test tests/Bloomfall.Game.Tests --filter JuiceMath` → RED (class missing) → GREEN;
  full `dotnet test tests/Bloomfall.Game.Tests` green (baseline 129 + new).

### Cycle 2: Breathing idle + Combat-gated anim clock (AC 1)

- [ ] **Failing test:** new `tests/Bloomfall.Game.Tests/JuiceWiringTests.cs`
  (source pins, ViewNodeBindingTests pattern — read .cs as text):
  - `Boot_AnimClock_AdvancesOnlyInCombatPhase`: Boot.cs pins a `_animTime` field
    advanced in `_Process` gated on `_run.Sim.Phase == RunPhase.Combat` (regex:
    animTime increment near `RunPhase.Combat` guard — mirrors Sim.cs:951–954
    `Sim.Advance` gate → Tending freezes idle motion).
  - `ViewSyncNode_AppliesBreathingToSpriteChildren_BottomEdgePinned`:
    ViewSyncNode.cs pins `JuiceMath.BreatheScale` usage in the enemy + organism
    sync loops, phase seeds derived from entity identity (tile coords for
    organisms, enemy Id), and the bottom-edge anchor re-pin: sprite child
    `Position.Y = SpriteCellPx * 0.5f * breatheScale` after scaling (keeps the
    bottom edge on the ground plane; `SpriteQuadOffset` interaction).
  - `SyncViews_TakesAnimTime`: `SyncViews` signature accepts the anim time
    (Boot passes it; no new per-frame allocation — plain float param).
- [ ] **Minimal implementation:**
  - `Boot.cs`: `private float _animTime;` — in `_Process`:
    `_animTime += _run.Sim.Phase == RunPhase.Combat ? (float)delta : 0f;` then
    `_viewSync.SyncViews(_run, _animTime);`. Boot log lines untouched (AC 8).
  - `ViewSyncNode.SyncViews(Run run, float animTime)`: store `_animTime`; apply
    breathing to the sprite children (new `_sprite` field references on
    `EnemyViewNode`/`OrganismViewNode`, set where the Sprite3D child is created
    in `ApplySprite`/`_Ready`; placeholder-quad path scales the node instead).
    Scale = `JuiceMath.BreatheScale(animTime, phaseSeed)`; child `Position.Y`
    re-pinned as above. **Do not touch `PixelSize`** (world-units-per-texel,
    M3a-003 loop-1 trap).
- [ ] **Data changes:** none.
- [ ] **Verify:** build; `dotnet test tests/Bloomfall.Game.Tests --filter JuiceWiring`
  RED→GREEN; full Game.Tests green; `dotnet test tests/Bloomfall.Sim.Tests` green (untouched).

### Cycle 3: Stage pop tween + Soloist gray-organ overlay (AC 2, AC 5)

- [ ] **Failing test:** add to `JuiceWiringTests.cs`:
  - `OrganismViewNode_GrowthStageSetter_StartsPopTween`: ClassBody pin on
    `OrganismViewNode` — the `GrowthStage` setter (change-detect path) starts a
    pop timer (field + `PopDurationSeconds`), and the sprite child scale is
    composed as `breathe × JuiceMath.PopScale(popT / PopDuration)` in one
    application point (no double-scale fight). Pop starts only post-`_Ready`
    (existing setter no-op guard kept).
  - `EnemyViewNode_Soloist_CarriesGrayOrganOverlay_PlaceholderPinned`
    (**evaluator AC 5 note**): ClassBody pin on `EnemyViewNode` —
    `SpriteKey == "soloist"` branch adds a gray organ overlay child (gray tint,
    named e.g. `"GrayOrgan"`), with the placeholder identity pinned in source:
    gray thorn placeholder until M6-001's sim copy field lands (hand-off comment
    required). No `thorn_s*.png` frame art exists in `res/sprites/frames/`
    (verified: bloom/bulb/maw/spire/stalk only) — the overlay is a gray
    placeholder quad, not a missing-texture Sprite3D (M0-003 bug-1 trap).
- [ ] **Minimal implementation:**
  - `OrganismViewNode`: `_sprite` child reference + `_popElapsed` timer;
    SyncViews (delta available from Boot via the anim-time path or a
    `SyncViews(run, animTime, delta)` param) advances `_popElapsed` while
    `< PopDurationSeconds` and composes the sprite scale as above.
  - `EnemyViewNode._Ready`: soloist branch — `ViewPlaceholders`-style gray quad
    (Color ≈ (0.55, 0.55, 0.58), 24×24, Position (0, 60, 0) on the body),
    comment: "GRAY THORN PLACEHOLDER — swap for the real copied organ when
    M6-001 exposes the sim copy field (GDD App B wave 12)".
- [ ] **Data changes:** none.
- [ ] **Verify:** build; filtered JuiceWiring RED→GREEN; full Game.Tests green.

### Cycle 4: Death → pile morph + pile stack + leak fallback (AC 3, AC 7)

- [ ] **Failing test:** add to `JuiceWiringTests.cs` + new
  `tests/Bloomfall.Game.Tests/JuicePoolSteadyTests.cs`:
  - `ViewSyncNode_ReleasedEnemiesBecomeMorphGhosts_PileTileGrowsIn_LeakFallsBackToFade`:
    ViewSyncNode.cs pins — released enemies no longer take the plain
    RemoveChild-only path: a wrapper-side `_morphGhosts` list (bounded, pooled,
    transient) shrinks/fades the node toward the tile via
    `JuiceMath.GhostScale/GhostAlpha(MorphT(t))`; the tile is derived with
    `ViewMath.TileFromWorld(view.RenderPosition)`; if
    `_viewSync.CorpsePiles` contains that tile → pile grow-in (`PileGrow`),
    else plain fade (leak-without-pile fallback — sim fact: leaks are consumed
    without a `CorpsePile`, Sim.cs:1108–1117; deaths form piles, Sim.cs:1420–1423).
  - `CorpsePileViewNode_MoundIsStack_NotSingleFlatQuad`: ClassBody pin —
    mound is a **stack of ≥3 quads** (mesh stack, ARCH §4.1 sanctioned; no new
    art asset needed), the existing members-scale formula
    `MathF.Min(2f, 0.6f + 0.25f * Members)` is KEPT (existing
    `ViewNodeBindingTests.CorpsePileViewNode_Node3D_MembersScaledPlaceholder`
    pin stays green), plus a grow-in tween on first appearance.
  - `JuicePoolSteadyTests.MorphCycle_TotalCreatedStaysFlat` (ViewSyncEntityTests
    pattern, headless `Run`): spawn enemy → sync → kill/remove → sync (ghost) →
    respawn: `ViewSyncCore.TotalCreated` stays flat across cycles (pool reuse);
    morph ghosts are wrapper-side and never touch any `ViewPool`.
- [ ] **Minimal implementation:**
  - `ViewSyncNode`: `_morphGhosts` list of ghost records (pooled Node3D quads or
    reused enemy nodes detached to ghosts); per-sync delta advances ghost timers,
    applies `GhostScale/GhostAlpha`, retires expired ghosts (list stays bounded —
    deaths are sparse; no per-frame alloc on the steady path).
  - `CorpsePileViewNode`: replace the single `_mound` quad with a 3-quad stack
    (bottom ~56×16, mid ~40×14, top ~24×12, bottom edges on the ground plane),
    same members-scale formula per quad, `_growElapsed` grow-in via
    `JuiceMath.PileGrow` when the pile first appears (set in SyncViews creation
    block; setter-driven like `Members`).
- [ ] **Data changes:** none (mesh stack — no `res/sprites/` art; VIS-002 stays `todo`-independent).
- [ ] **Verify:** build; filtered JuiceWiring/JuicePoolSteady RED→GREEN; full Game.Tests green.

### Cycle 5: Projectile tracer + hit flash (AC 4)

- [ ] **Failing test:** add to `JuiceWiringTests.cs`:
  - `ProjectileViewNode_TracerStretchedQuad_NotEightPxDot`: ClassBody pin —
    `ProjectileViewNode` child is a stretched tracer quad (width ~8 px, length
    driven by travel), not the bare 8×8 dot; transparent-pass material at
    `ViewSpriteMaterial.RenderPriority` (VIS-001 BUG-01/02 sort lesson — tracer
    must beat ground/tint sort); ViewSyncNode projectile loop pins
    `JuiceMath.TracerLength/TracerYaw` usage (orientation along flight
    direction, length clamped to travelled distance).
  - `ProjectileRelease_FlashesTargetEnemy_OrRidesMorphGhost`: released-projectile
    loop pins — on resolution, flash the target enemy node if still alive
    (`JuiceMath.FlashIntensity` over `FlashDurationSeconds`; sprite `Modulate`
    white pulse via a cached Color field — no alloc); if the target is already
    released (killed by this projectile), the flash rides the morph ghost
    (white tint before fade).
- [ ] **Minimal implementation:**
  - `ProjectileViewNode`: quad "Tracer" (8 px wide base, unshaded thorn-green
    `ViewSpriteMaterial.For`-style transparent material at RenderPriority 10),
    `_tracerMesh`/scale fields set per sync.
  - `ViewSyncNode` projectile loop: compute `TracerTransform` from the existing
    `from/to/dir/dist/travelledPx` values; set node rotation around Y from
    `TracerYaw` and child scale from `TracerLength` (keep the position advance
    formula unchanged). Flash timers advanced in SyncViews (delta available).
- [ ] **Data changes:** none.
- [ ] **Verify:** build; filtered JuiceWiring RED→GREEN; full Game.Tests green.

### Cycle 6: Vent embers + spore drift + juice QA hook markers (AC 4 particles, AC 9 tooling)

- [ ] **Failing test:** add to `JuiceWiringTests.cs`:
  - `Boot_VentEmberParticles_AtBothVents`: Boot.cs pins — `GPUParticles3D`
    setup at both golden-map vents ((12,0) → world (800, 0, 32) and (23,8) →
    (1504, 0, 544) via `ViewMath.TileCenterWorld`; `data/maps/heartwood.json`
    is read-only source), ember-orange process material.
  - `Boot_SporeDrift_AmbientParticles`: ambient `GPUParticles3D` spore drift
    over the garden (grid-extent emission box).
  - `JuiceMath_HasZeroGodotDependencies`: JuiceMath.cs text pin — no
    `using Godot` (AC 6 contract).
  - `SpriteQaHook_LogsJuiceMarkers`: the `--sprite-qa` hook logs pinned
    juice-QA marker lines (e.g. `Bloomfall juice QA — embers at vents, spores drifting`)
    for step 6b greps; existing `SpriteQaHookTests` pins stay green.
- [ ] **Minimal implementation:** `Boot._Ready` (after view-layer construction):
  code-built `GPUParticles3D` ×2 at the vent world positions + 1 ambient spore
  emitter (process materials: embers orange (1.0, 0.55, 0.2), small amount,
  ~3 s lifetime, looping; spores pale green, slow drift). Record the
  GPUParticles-vs-MultiMesh choice for impl-report (AC 4). Extend the
  `--sprite-qa` hook with the marker log lines (no state changes — the hook
  already seeds soloist + fed bulb, which is exactly what step 6b needs).
- [ ] **Data changes:** none.
- [ ] **Verify:** build; filtered JuiceWiring RED→GREEN; full Game.Tests green;
  `dotnet run --project tools/SyncData`; **headless smoke gate (GPUParticles
  proof point — first particle use in the project):**
  `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .`
  (background-kill after a few seconds — macOS has no `timeout`), expect zero
  SCRIPT ERROR and unchanged boot log lines (`Bloomfall boot — run seeded`,
  `Bloomfall sim tick — tick=`).

## Branch

`sdlc/VIS-004-juice-pass` (orchestrator sets up; no commits from this step).

## Verification commands (full pass, finish dispatch)

```
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests
dotnet run --project tools/SyncData
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .   # kill after a few seconds; zero SCRIPT ERROR
```

Baseline: Game.Tests 129 (knowledge m3a-007; re-confirm at step 5) + new tests
(JuiceMathTests ≈ 6, JuiceWiringTests ≈ 10, JuicePoolSteadyTests ≈ 1).
Sim.Tests untouched — stays green.

## Step 6b QA evidence (AC 9 — execution half, not a cycle)

GUI run with `--sprite-qa` (Boot.cs:317–355 seeds all 7 enemy types incl.
soloist at the vents + bulb fed to s2): screenshots →
`PROGRESS/shared/VIS-004/evidence/`:
- `breathe-offset.png` ×2 (sprite scale differs at two anim times in Combat;
  plus a Tending frame proving the freeze);
- `stage-pop.png` (feed the bulb again → overshoot frame);
- `death-morph.png` (enemy killed by the planted bulb → ghost shrink + pile
  grow-in; a leaked enemy with no pile → plain fade);
- `soloist-overlay.png` (AC 5 explicit screenshot — evaluator note);
- `vents-embers-spores.png` (ember particles at (12,0)/(23,8) + spore drift).
BACKLOG-005 (`--qa-script`) gap flagged in impl-report; re-plan onto the harness
if it lands before step 6b.

## Out of scope for this task

- `Bloomfall.Sim` core (no new sim fields; stage via `GrowthStage`, death via
  view release, piles via `State.CorpsePiles`, vents via map data).
- M6-001's sim copy mechanic (view overlay only; placeholder hand-off recorded).
- Feral rules (M5); ember veins in scope only as particle treatment.
- VIS-002 ground/tile art (pile mesh stack stands alone), VIS-005 HUD, audio (M7-003).
- New sprite art assets: pile = mesh stack, gray organ = gray placeholder quad —
  no `res/sprites/` or `data/` changes (if step 5 adds art anyway, it belongs
  under `src/Bloomfall.Game/res/sprites/` — SyncData copies `data/` only).

## Risks / fallbacks

1. **GPUParticles headless proof (Risk 4):** unproven in this project; the
   Cycle 6 headless smoke gate is the proof point. If the dummy rasterizer
   errors → fall back to MultiMesh-driven drift; record the choice in
   impl-report (AC 4 mandates the record either way).
2. **Sprite3D scale-vs-anchor trap (Risk 6):** scale the sprite *child*, never
   `PixelSize` (world-units-per-texel; 96 made the 9216-unit blob). After
   scaling by `s`, re-pin child `Position.Y = SpriteCellPx * 0.5f * s` so the
   bottom edge stays on the ground plane.
3. **Pop × breathe scale composition:** both drive the same sprite child —
   compose once (`breathe × pop`) at a single application point in SyncViews;
   the pop timer lives wrapper-side, no second scale writer.
4. **Morph ghost pool discipline (Risk 5):** ghosts are a bounded wrapper-side
   list with timed retirement; they never touch `ViewPool` — `TotalCreated`
   flatness is pinned by `JuicePoolSteadyTests.MorphCycle_TotalCreatedStaysFlat`.
5. **Existing pin compatibility:** keep `MathF.Min(2f, 0.6f + 0.25f * Members)`
   (ViewNodeBindingTests pin), the `--sprite-qa` detection/seed/log pins
   (SpriteQaHookTests), and both boot log lines (AC 8). New pins are additive.
6. **Soloist organ identity (Risk 2):** no thorn frame art exists
   (`res/sprites/frames/` has bloom/bulb/maw/spire/stalk only) — overlay is a
   pinned gray placeholder quad; M6-001 hand-off comment required in source.
7. **Kill-vs-leak distinction (Risk 3):** released enemies are checked against
   `State.CorpsePiles` for the last tile (deaths form piles Sim.cs:1420–1423;
   leaks don't, Sim.cs:1108–1117) — pile-tile → grow-in morph, else plain fade.
8. **BACKLOG-005 gap:** evidence uses the real `--sprite-qa` hook + screenshots;
   flag in impl-report; re-plan if BACKLOG-005 lands before step 6b.
9. **Stale-assembly checklist (AC 3 standing item):** SyncData → build →
   restart/reload the Godot editor before any GUI run — applies to step 5's
   smoke gate and step 6b.