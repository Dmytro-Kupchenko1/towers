---
story-key: VIS-004-juice-pass
step: 1
subject: PROGRESS/stories/VIS-004-juice-pass/story.md
subject-revision: 897733a + 04221022
produced-at: 2026-12-26 10:46
---

# Story Plan: VIS-004-juice-pass

## Restated story

As a player, I want organisms to breathe, growth stages to pop, deaths to morph
into visible piles, projectiles to have tracers and hit flashes, and spores/embers
to drift, so the game feels alive instead of a moving spreadsheet. This is the M7
"juice pass" (ARCHITECTURE §8): a pure view-layer animation pass over the existing
ViewSync/ViewSyncNode stack — sim core untouched, all juice reads `RunState`/view
state only.

## Acceptance criteria

1. **Breathing idle (GDD §Art: respiration, not bobbing):** every organism and
   enemy sprite child breathes as a deterministic scale oscillation (not a vertical
   position bob) computed by a pure helper from (animation time, per-entity phase
   seed); phase seeds differ per entity (tile coords / enemy id derived — no
   unison pulsing, no `System.Random`). The animation clock advances only when
   `RunPhase == Combat` — mirroring `Sim.Advance`'s gate, so Tending (and every
   other non-Combat phase) freezes idle motion.
2. **Stage swap pop:** when `OrganismViewNode.GrowthStage` changes, a short
   sprout/unfurl scale tween plays (overshoot above 1.0, then settle to 1.0) on the
   sprite child, driven by a pure tween-curve helper; view-side only (stage already
   arrives via `OrganismViewNode.GrowthStage` — no sim change).
3. **Death → pile morph:** when an enemy view is released (killed or leaked), the
   node wrapper no longer pops the node out immediately: a short-lived morph ghost
   at the enemy's last render position shrinks/fades toward the tile while a pile
   present at that tile grows its mound in (pure morph-curve helper). Enemies that
   leak without a pile (leak consumes them — no `CorpsePile` forms) fall back to a
   plain shrink/fade. Piles render as a visible mound/stack (stacked quads/mesh
   stack or a new pile sprite), not a single flat rectangle — new pile art, not
   dependent on VIS-002 (which is `todo`).
4. **Combat juice:** projectile views render as a stretched tracer quad oriented
   along the flight direction (length from travelled distance), not the 8 px dot;
   a projectile resolving triggers a short hit flash on its target enemy's node;
   vent ember particles at the golden map's two vents ((12,0) north, (23,8) east —
   `data/maps/heartwood.json`); ambient spore drift over the garden. Particles are
   GPUParticles (ARCHITECTURE §4.1 names GPUParticles for spores/ash) — record the
   GPUParticles-vs-MultiMesh choice in impl-report.
5. **Soloist copy visual lands here:** M6-001 is `todo`, so M3a-004's deferred
   "gray organ on body" (GDD Appendix B wave 12: "it sprouts a gray version of the
   player's organ on its body") lands in this story: the Soloist enemy view carries
   a gray organ overlay child sprite. With no M6-001 sim copy field yet, the organ
   identity is a pinned placeholder (gray thorn) until M6-001 exposes it — record
   the hand-off note.
6. **Pure-core testability:** breathing phase/scale, pop tween curve, morph curve,
   and tracer orientation/length math live in a pure static helper (ViewMath
   pattern — extend `ViewMath` or add `View/JuiceMath.cs`) with zero Godot types,
   tested headlessly in `tests/Bloomfall.Game.Tests`; scene-tree code stays thin
   (SpriteQaHookTests/SceneBindingTests source-pin pattern for the wiring).
7. **No steady-state per-frame allocation (ViewPool contract):** juice state lives
   in pooled view records / preallocated node fields; `ViewSync` pool `TotalCreated`
   does not grow on steady-state syncs; existing ViewPool/ViewSync tests stay green.
8. **Build/test/log contract:** `dotnet build BLOOMFALL.sln` 0 errors; Sim.Tests and
   Game.Tests green (Game.Tests baseline 129 + new tests); headless boot log lines
   unchanged (`Bloomfall boot — run seeded`, `Bloomfall sim tick — tick=`); headless
   smoke run (`Godot --headless`) shows no SCRIPT ERROR.
9. **QA evidence:** GUI capture sequence in `PROGRESS/shared/VIS-004/evidence/`
   showing (a) a breathe offset between two frames (sprite scale differs at two
   animation times), (b) a stage pop, (c) a death morph. Tooling reality: `--qa-script`
   does not exist yet (BACKLOG-005 is `todo`) — capture via the existing `--sprite-qa`
   GUI hook (extended with a juice-QA sequence or a new flag) + viewport screenshots;
   flag the BACKLOG-005 gap in impl-report.

## Scope

**In:** `src/Bloomfall.Game/View/` (ViewSyncNode.cs node classes — breathing, pop
tween, morph ghosts, hit flash, tracer; ViewSync.cs release bookkeeping if needed;
ViewMath.cs or new JuiceMath.cs pure helper); `src/Bloomfall.Game/Scenes/Boot.cs`
(anim clock + phase freeze, particle setup, QA hook extension); new view sprite
assets under `src/Bloomfall.Game/res/sprites/` (pile mound, gray organ overlay) if
art is added; `tests/Bloomfall.Game.Tests/` (pure math + pool + source pins).

**Out:** `Bloomfall.Sim` core (no new sim fields — stage arrives via `GrowthStage`,
death via view release, piles via `State.CorpsePiles`, vents via map data); M6-001's
sim copy mechanic (only the view overlay lands here); Feral rules (M5 — ember veins
are in scope only as particle/emissive treatment); VIS-002 ground art (todo — pile
art stands alone); VIS-005 HUD theme; audio (M7-003).

## Touchpoints

- `src/Bloomfall.Game/View/ViewSyncNode.cs` — EnemyViewNode / OrganismViewNode /
  CorpsePileViewNode / ProjectileViewNode: breathing child scale, pop tween trigger,
  morph ghosts + hit flash + tracer rendering; release handling.
- `src/Bloomfall.Game/View/ViewSync.cs` — pure core: release bookkeeping for morphs
  (must stay alloc-free; likely unchanged if morph state lives wrapper-side).
- `src/Bloomfall.Game/View/ViewMath.cs` or new `View/JuiceMath.cs` — pure breathing/
  tween/morph/tracer math.
- `src/Bloomfall.Game/Scenes/Boot.cs` — animation clock (advances only in Combat),
  GPUParticles setup (vents + spore drift), `--sprite-qa`/juice-QA hook extension.
- `src/Bloomfall.Game/res/sprites/` — new pile/gray-organ sprites (SyncData copies
  `data/` only; sprites live in res/ — verify path convention in step 3).
- `tests/Bloomfall.Game.Tests/` — new juice math tests, pool/steady-state tests,
  source pins (SpriteQaHookTests pattern).

## Dependencies & constraints

- **None** (`depends-on: []`; no story dependencies).
- GDD §Art (line 250): "Organisms visibly *breathe* — idle animation is respiration,
  not bobbing." GDD §VFX (line 254): "Growth is the star juice... Death animations
  turn enemies into visible compost piles."
- ARCHITECTURE §4.1: growth = sprite/scale stage swaps with sprout/unfurl/wilt VFX
  (GPUParticles: spores, ash, ember-orange Feral veins); corpse piles are visible
  mesh/sprite stacks. ARCHITECTURE §7: pooled views, no per-frame allocations in
  ViewSync. ARCHITECTURE §8 M7 exit criterion names the "juice pass".
- Determinism: view juice is presentation float math (ViewMath precedent: "float
  trig is view projection only — pinned geometry, not rule code"); phase seeds
  derive deterministically from entity identity (tile/id) — no new RNG streams.
- Tending freeze: `Sim.Advance` gates on `Phase == Combat` — the view anim clock
  mirrors that gate (AC 1).
- VIS-001 lesson (ViewSyncNode.cs header): entity quads need the transparent-pass
  `ViewSpriteMaterial` at RenderPriority 10 to beat ground/tint sort — new tracers/
  morph quads/particles must respect the same pass ordering.
- Headless xunit: no scene-tree instantiation; Node3D/GPUParticles code paths prove
  out via the headless smoke gate only (M3a-007 field-4 precedent).
- Numbers trace to data/: vents from `data/maps/heartwood.json`; no new game numbers
  (juice timing constants are presentation constants like `TileSizePx = 64`).

## Risks & open questions

1. **BACKLOG-005 gap:** `--qa-script` doesn't exist (story `todo`). AC 9 uses the
   real `--sprite-qa` GUI hook + screenshots. If BACKLOG-005 lands before step 6b,
   re-plan evidence capture onto the harness.
2. **Soloist organ identity:** M6-001 (sim copy mechanic) is `todo`, so the overlay
   organ is a pinned placeholder (gray thorn) here; record the hand-off so M6-001
   swaps in the real copied organ when it lands.
3. **Leaked enemies have no pile** (leak consumes them; `CorpsePiles.Add` runs only
   on death paths) — AC 3's fallback (plain shrink/fade) covers it; verify in step 5.
4. **GPUParticles headless behavior** is unproven in this project (no particles
   exist yet) — the headless smoke gate is the proof point; if the dummy rasterizer
   errors, fall back to MultiMesh-driven drift (record choice per AC 4).
5. **Morph pool discipline:** morph ghosts are transient Node3D nodes; keep them in
   a bounded wrapper-side list/pool so `ViewSync.TotalCreated` stays steady (AC 7)
   and no per-frame alloc leaks into the pure core.
6. **Sprite3D breathing mechanics:** scale the sprite child node (not `PixelSize` —
   world-units-per-texel, M3a-003 loop-1 trap); bottom-center anchor offset
   (`SpriteQuadOffset`) interacts with scale — impl must keep the bottom edge on the
   ground plane while breathing (scale around the anchor).
7. **Pile art choice:** VIS-002 (ground/tile art) is `todo` — pile art must not
   depend on it; new standalone pile sprite or a mesh stack (ARCH §4.1 allows both).

## Suggested test strategy

- **`tests/Bloomfall.Game.Tests` (xunit, headless):**
  - Pure math (JuiceMath/ViewMath extension): breathing phase seed differs per
    entity; scale oscillates sinusoidally within amplitude; pop tween overshoots >1
    and settles to 1; morph curve monotonic shrink/fade; tracer orientation/length
    pins (zero-length and unit-length cases).
  - ViewSync/pool: steady-state syncs keep `TotalCreated` flat (existing
    ViewPoolTests pattern extended for morph/release bookkeeping).
  - Source pins (SpriteQaHookTests/SceneBindingTests pattern): Boot anim clock
    gated on `Phase == Combat`; GPUParticles setup present; `--sprite-qa` hook
    extended (or juice flag) with the log line step 6b greps; OrganismViewNode
    GrowthStage setter triggers the tween.
- **Headless smoke gate:** `Godot --headless .` run, zero SCRIPT ERROR (GPUParticles
  proof point).
- **GUI evidence (step 6b):** `--sprite-qa`-driven screenshot sequence →
  `PROGRESS/shared/VIS-004/evidence/` per AC 9.