---
story-key: VIS-004-juice-pass
step: 1
subject: PROGRESS/stories/VIS-004-juice-pass/story.md
subject-revision: 897733a + 04221022
produced-at: 2026-12-26 10:46
---

# Brief: VIS-004-juice-pass

## Story

The M7 "juice pass": a pure view-layer animation pass over the ViewSync/ViewSyncNode
stack — organisms breathe (respiration-scale idle, phase-offset), growth-stage swaps
pop (overshoot tween), deaths morph into visible corpse piles, projectiles get tracers
+ hit flashes, vents get ember particles, spores drift over the garden. Sim core
untouched; Tending-phase freeze freezes view idle motion too; ViewPool no-alloc
contract holds. M6-001 is `todo`, so the Soloist "gray organ on body" visual lands
here. Story: `PROGRESS/stories/VIS-004-juice-pass/story.md`.

## Acceptance criteria

1. Breathing idle: per-entity deterministic phase-offset scale oscillation (respiration,
   not bobbing) via a pure helper; anim clock advances only when `RunPhase == Combat`
   (mirrors `Sim.Advance` gate → Tending freezes).
2. Stage swap pop: `OrganismViewNode.GrowthStage` change triggers a short overshoot→settle
   scale tween on the sprite child; view-side only.
3. Death → pile morph: released enemy views (killed or leaked) shrink/fade toward the tile
   via a pure morph curve instead of popping out; a pile at the tile grows in; leak-without-
   pile falls back to plain fade. Piles render as a visible mound/stack (new art, not
   VIS-002-dependent).
4. Combat juice: projectile tracer (stretched quad along flight direction, not 8px dot);
   hit flash on target when a projectile resolves; vent ember particles at (12,0)/(23,8)
   (`data/maps/heartwood.json`); ambient spore drift. GPUParticles (record choice).
5. Soloist copy visual: gray organ overlay child on the Soloist view node (GDD App B wave
   12); organ identity is a pinned placeholder (gray thorn) until M6-001's sim field lands.
6. Pure-core testability: breathing/tween/morph/tracer math in a pure static helper
   (ViewMath pattern or new `View/JuiceMath.cs`), zero Godot types, headless tests.
7. No steady-state per-frame allocation (ViewPool contract); pool `TotalCreated` flat on
   steady syncs.
8. Build/tests/log contract: `dotnet build` 0 errors; both test suites green (Game.Tests
   baseline 129); headless boot log lines unchanged; headless smoke no SCRIPT ERROR.
9. QA evidence in `PROGRESS/shared/VIS-004/evidence/`: breathe offset between two frames,
   a stage pop, a death morph — captured via the real `--sprite-qa` GUI hook (`--qa-script`
   does not exist; BACKLOG-005 `todo` — flag the gap).

## GDD excerpts

- §Art (line 250): "Organisms visibly *breathe* — idle animation is respiration, not bobbing."
- §VFX (line 254): "Growth is the star juice: everything sprouts, unfurls, wilts. Death
  animations turn enemies into visible compost piles, reinforcing the economy loop visually."
- App B wave 12 (lines 443–444): "Body: a blighted Bulb-frame Soloist... 300 HP, immune to
  knockback." / "Copy mechanic: ... Visual: it sprouts a gray version of the player's organ
  on its body."

## Architecture constraints

- §4.1: "Organism growth = sprite/scale stage swaps with sprout/unfurl/wilt VFX (GPUParticles:
  spores, ash, ember-orange Feral veins)." "Corpse piles are visible mesh/sprite stacks that
  visibly rot."
- §7: "Godot side: pooled views, MultiMesh for ground, no per-frame string lookups or
  allocations in `ViewSync`."
- §8 M7 exit criterion names a "**juice pass**" — this story owns it.
- Sim gate (Sim.cs:951): `Advance` returns early unless `Phase == RunPhase.Combat` — the
  view anim clock mirrors this.

## Consistency notes

None relevant (no pile/leak contradictions in CONSISTENCY_AUDIT; pile formation is
sim-pinned: every death adds a `CorpsePile` (Members≥1, Sim.cs:1489+), merge at ≥3 within
Chebyshev 1; leaked enemies are consumed without a pile).

## Knowledge

- `2026-12-m3a-003-25d-view-conversion.md` — D1–D4 pins: 64px tile, 1 unit = 1 px,
  `Sprite3D` YBillboard children at `SpriteQuadOffset (0,48,0)`, `PixelSize` = world units
  per texel (loop-1 trap: 96 made a 9216-unit blob), transparent-pass `ViewSpriteMaterial`
  RenderPriority 10 (VIS-001 BUG-01/02 sort lesson), lit ground + WorldEnvironment.
- `2026-12-m3a-007-25d-depth-pass.md` — pitch 50°/yaw 10°, extruded ground boxes (top y=0),
  SSAO; headless dummy-rasterizer no-crash proof pattern for 3D features (GPUParticles proof
  point precedent).
- `2026-12-m3a-002-hud-fertility-soil.md` — pure `HudModel` core + thin Godot projections;
  explicit Control sizing (BUG-01); rot decals key off `corpse_pile.rot_threshold_seconds`.
- `2026-12-m3a-001-playable-loop-input.md` — `--scripted-loop` headless hook; `--sprite-qa`
  is the GUI sprite smoke hook (Boot.cs:317–325); macOS has no `timeout` — background-kill
  caps for local Godot runs.

## Touchpoints

- `src/Bloomfall.Game/View/ViewSyncNode.cs` — the four entity node classes; breathing, pop
  tween, morph ghosts, hit flash, tracer, release handling (409 lines, read fully).
- `src/Bloomfall.Game/View/ViewSync.cs` — pure pooled sync core (266 lines); release lists
  per entity kind; keep alloc-free.
- `src/Bloomfall.Game/View/ViewMath.cs` — pure presentation math (208 lines); extend or add
  `View/JuiceMath.cs` for breathing/tween/morph/tracer.
- `src/Bloomfall.Game/View/ViewPool.cs` — pooling contract (TotalCreated bookkeeping = test
  surface for AC 7).
- `src/Bloomfall.Game/Scenes/Boot.cs` — `_Process` drives `SyncViews` every frame (line ~400);
  add anim clock (Combat-only), GPUParticles setup, extend `--sprite-qa` hook.
- `src/Bloomfall.Game/res/sprites/` — frames/*.png (bulb/stalk/maw/bloom/spire _s0–_s3),
  enemies/*.png (7 types incl. soloist); new pile/gray-organ sprites go here.
- `data/maps/heartwood.json` — vents (12,0)/(23,8) (read-only; no sim change).
- `tests/Bloomfall.Game.Tests/` — ViewMathTests/ViewPoolTests/ViewSyncEntityTests/
  SpriteQaHookTests patterns to follow.

## Verification commands

```
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Sim.Tests
dotnet test tests/Bloomfall.Game.Tests
dotnet run --project tools/SyncData   # before any Godot run
cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .   # kill after a few seconds; expect zero SCRIPT ERROR
```