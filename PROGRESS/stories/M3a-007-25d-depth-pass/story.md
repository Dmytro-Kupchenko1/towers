---
story-key: M3a-007-25d-depth-pass
state: in test
lane: full
depends-on: [M3a-003-25d-view-conversion]
branch: sdlc/M3a-007-25d-depth-pass
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/24
---

# User Story: 2.5D depth pass — tile thickness, shadows/AO, re-pitched camera

## Story

As a player, I want the Heartwood board to read as genuine 2.5D — tiles with visible
thickness, entities casting contact shadows, and an angled camera with real depth cues —
so the scene stops reading as a squashed top-down map with stickers on it.

## Context

- M3a-003 (PR #20) delivered engine-level 2.5D: Node3D root, orthographic `Camera3D`
  at `rotation X = −30` (30° above horizon, yaw 0), MultiMesh ground of **flat** 64px
  quads at y = 0, Y-billboard `Sprite3D` entities. QA evidence
  (`PROGRESS/stories/M3a-003-25d-view-conversion/evidence/ac9-wave1-2.5d.png`) shows the
  result reads as flat 2D. Three root causes, all view-layer:
  1. **Zero-thickness plane:** ground quads at y = 0; the only lifts are +1 (markers),
     +2 (soil tint), +3 (rot decals) against 64-unit tiles — sub-pixel. No tile sides,
     no elevation (`GridRenderer.cs` `GroundTransform`, `MarkerLift`).
  2. **Ortho + shallow pitch + zero yaw:** the only depth cue is vertical foreshortening
     `sin(30°) = 0.5` (`ViewMath.cs` `PitchDegreesFromVertical = 60`, `FitCamera`
     `projectedHeight`); no perspective convergence, no tile sides → an anamorphically
     squashed top-down render.
  3. **No lighting depth cues:** one straight-down `DirectionalLight3D` (energy 1.25) +
     flat ambient, explicitly no shadows; no SSAO/fog/sky. Base-vs-lane contrast measured
     12/255 (`Boot.cs` environment block, `GridContrastTests`).
- ARCHITECTURE §4 specified "flat tile grid via MultiMesh quads … billboard sprites" and
  §10 Q1 tied 2.5D readability to "the Crown's verticality" — the perceptual half of 2.5D
  was never built; M3a-003 implemented the spec literally.
- M3a-003 knowledge entries pin the MultiMesh/Godot 4.8 traps this pass inherits
  (Transform3D format, `UseColors` only while `InstanceCount == 0`, fat custom AABB for
  flat instances, unshaded `MaterialOverride` draws nothing, full-height ortho `size`).

## Acceptance criteria (draft — refined in step 1)

- [ ] Decision recorded in `PROGRESS/knowledge/`: tile extrusion height (world units) and
      side-albedo shading, shadow setup (light energy, shadow extents), AO setup, and the
      new camera pitch/yaw (e.g. 45–55° from vertical, yaw 0–15°, or true iso 45°/≈35.26°);
      ortho-vs-perspective choice stated.
- [ ] Ground tiles render as extruded boxes/bricks with visible sides at the decided
      height; per-kind colors (Base/Lane/Vent/RootNode/Heartwood) preserved;
      `GridFeatureLayout`/`GridMeshLayout` stay pure and tested cores.
- [ ] Shadows live: `DirectionalLight3D` casts contact shadows from sprites/markers onto
      the ground; SSAO (or equivalent AO) enabled on the `WorldEnvironment`.
- [ ] Camera re-pitched/yawed per the recorded decision; `ViewMath` (`PitchDegreesFromVertical`,
      `FitCamera`, `WorldToScreen`, `TileFromScreen`) and its tests re-pinned for the new
      angle; tile picking stays exact (corner pins (0,0)/(23,15) + oblique ray pins).
- [ ] Headless smoke gate passes (shadows/AO must not crash the dummy rasterizer); CI
      godot-boot green; Sim/Game/Tool suites green with sim diff empty.
- [ ] Screenshot evidence: the same Heartwood wave-1 march renders as readable 2.5D —
      visible tile sides, contact shadows, angled grid (not a squashed top-down field).

## Constraints / notes

- View-only change: `Bloomfall.Sim` untouched, determinism contract unaffected.
- Tile extrusion is visual only — picking, marching, and `ViewSync` stay on the y = 0
  plane; entity anchors/offsets unchanged.
- Headless-safe per the ViewMath/GridMeshLayout pure-core pattern; all new angle math
  testable without Node3D/scene tree.
- M3a-003 MultiMesh traps apply to the extrusion pass (see Context); flat-instance AABB
  fatness must be re-derived for the new height/pitch.
- Independent of M3a-005 sprite coverage: placeholder sprites stay; the depth pass must
  not block or depend on the art pipeline.
- HUD/`DreamModal` (CanvasItem overlays) untouched.