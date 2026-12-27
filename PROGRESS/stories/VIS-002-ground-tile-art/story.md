---
story-key: VIS-002-ground-tile-art
state: in test
lane: full
depends-on: []
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (View/GridRenderer.cs, View/SoilTintView.cs, View/RotTileView.cs + new ground textures + tests). Q2–Q5 yes (no sim-rule/GDD changes; ground art is view-layer; GridMeshLayout pure core stays behavior-identical)."
branch: sdlc/VIS-002-ground-tile-art
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/30
---

# User Story: Painterly ground — the map stops being a flat brown slab

As a player, I want the ground to read as painterly soil, lanes, vents, root
nodes and Heartwood with per-tile variation, so the battlefield has texture and
place instead of one untextured parallelogram of flat color.

## Context

- 2026-12-25 visual audit: `View/GridRenderer.cs` builds the whole 24×16 map as
  solid-albedo extruded boxes ("placeholder colors; production sprites are
  M1-004" — M1-004 never delivered ground art). `View/SoilTintView.cs` then
  drapes **one map-wide quad at alpha 0.5** with the band hue
  (`Ui/HudModel.cs` `SoilHues[0] = #b0a18c` sandy), washing the entire map to a
  single muddy brown; base/lane/root contrast disappears (QA screenshot).
- `View/RotTileView.cs` rot decals are flat solid-color quads (`RotColor`).
- ARCHITECTURE §4.1 promises "flat tile grid rendered via MultiMesh/instanced
  quads **with the painterly tile art**"; §15 makes soil readability a rendering
  requirement (giant meter + tint + rot decals).
- Existing pure core to preserve: `GridFeatureLayout`/`GridMeshLayout.Build`
  (precedence Heartwood > Vent > RootNode > Lane > Base), `ExtrusionDepth = 16`,
  64px pitch, per-kind MultiMeshes, fat CustomAabb frustum fix.

## Acceptance criteria (draft — refined in step 1)

- [ ] Seamless painterly albedo textures for the five ground kinds (Base, Lane,
      Vent, RootNode, Heartwood) shipped under `res/sprites/ground/` (view
      assets, not `data/` JSON), style-matched to the entity sheets.
- [ ] Ground MultiMeshes use the textures; **per-tile variation** so 384 tiles
      do not read as one repeated stamp (UV offset/flip per instance, or 4
      variant MultiMesh sets, or instance-color jitter — record the choice).
- [ ] Soil tint becomes a multiply/overlay layer that **preserves band
      readability** (§15): each fertility band's hue still clearly distinguishable
      on screen; keep the QA lane-vs-base delta convention (≥8/255) or re-pin it
      deliberately with rationale in the worklog.
- [ ] Rot decals get a texture (organic rot patch), still pooled quads on the
      existing +3 lift layer.
- [ ] Pure-core coverage: `GridMeshLayout.Build` behavior unchanged (existing
      tests green); new variant-assignment logic tested headless (ViewMath/
      GridMeshLayout pure pattern).
- [ ] QA evidence: GUI screenshots at two fertility bands in
      `PROGRESS/shared/VIS-002/evidence/` showing textured ground + readable band tint.
- [ ] `dotnet build BLOOMFALL.sln` + both test suites green.

## Constraints / notes

- Sim core and `RunState` untouched; tint/rot/ground stay read-only projections.
- Tile pitch 64px, extrusion 16, y-layer offsets (ground 0 / markers +1 / tint
  +2 / rot +3) unchanged — z-fighting plan (Risk 8) still holds.
- Textures are 64px-source or tileable 128px; no external asset pipeline deps.
- Heartwood is the warm amber anchor of the map (GDD Appendix B) — coordinate
  hue with VIS-003's environment re-pin so the two agree.