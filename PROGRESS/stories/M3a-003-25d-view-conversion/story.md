---
story-key: M3a-003-25d-view-conversion
state: in test
depends-on: [M1-004-wave-one-playable-loop]
branch: sdlc/M3a-003-25d-view-conversion
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/20
---

# User Story: 2.5D view conversion — angled camera over a 3D tile grid

## Story

As a player, I want the Heartwood rendered in the specified 2.5D presentation — 3D
scene, angled orthographic-ish camera, tile grid as meshes/instances, entities as
billboard sprites — instead of the current flat top-down Node2D rect soup.

## Context

- Audit finding D2: ARCHITECTURE header + §4.1 specify "2.5D presentation … 3D scene at
  an angled orthographic-ish camera"; reality is pure `Node2D` + `Camera2D`,
  `gl_compatibility` renderer, flat 64px colored rects (`GridRenderer._Draw`). No story
  owned the conversion — it fell through the spec-to-backlog gap.
- Open Questions #1/#2 (ARCH §10) are unresolved and MUST be answered in this story:
  tile resolution & camera pitch (e.g. 64px tiles at 60°), and sprite format (billboard
  vs 3D cutout vs 2D-over-3D planes). Record the decision in PROGRESS/knowledge/.
- GDD §12 art direction (painterly, warm amber vs ash gray) constrains the look but
  never mandates a camera — 2.5D is an ARCH decision, so this is arch-vs-impl repair.

## Acceptance criteria (draft — refined in step 1)

- [ ] Decision recorded (knowledge/ entry): camera pitch/zoom, tile pixel size, sprite
      format, renderer choice.
- [ ] `project.godot` renderer switched off `gl_compatibility` (forward_plus or mobile
      per decision); Boot scene becomes a Node3D root (or keeps Node2D UI layered over
      a 3D world via SubViewport if the decision says so).
- [ ] `Camera3D` at the decided angle framing the full 24×16 grid; viewport-fit logic
      replaces the current Camera2D zoom hack.
- [ ] Tile ground rendered as mesh/MultiMesh with lane/vent/root-node/heartwood
      distinction preserved (GridFeatureLayout stays the pure, tested core).
- [ ] Entities (organisms, enemies, corpses, projectiles) render as billboarded
      sprites anchored to tile centers; `ViewSync`/`ViewPool` patterns preserved.
- [ ] `ViewMath` grid→world mapping updated for the new projection; tile picking
      (mouse→tile) still exact (inverse-project through the camera).
- [ ] Headless smoke gate passes; CI godot-boot job green with the new renderer.
- [ ] Screenshot evidence: same Heartwood march renders in 2.5D.

## Constraints / notes

- Sim is untouched — pure view-layer change; determinism contract unaffected.
- Headless (`--headless`) runs must not crash on the 3D scene (Node3D is fine headless;
  keep testable math in pure classes per the ViewMath/ViewPool pattern).
- Sprite coverage completion is M3a-005; this story may keep placeholder quads where
  sprites are missing, but the pipeline must accept real sprites.