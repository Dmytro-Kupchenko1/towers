---
story-key: VIS-003-environment-repin
state: done
lane: full
depends-on: []
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (Scenes/Boot.cs environment+light block, WorldEnvironment config, tests/Bloomfall.Game.Tests contrast tests). Q2–Q5 yes (no sim-rule/GDD changes; lighting is view-layer; GridContrastTests thresholds re-pinned deliberately)."
branch: —
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/26
---

# User Story: Environment re-pin — warm Eternal-Summer light, glow, fog, tone map

As a player, I want the Heartwood lit as the GDD's Eternal Summer (warm amber,
glowing ember accents, depth fog, shaped shadows), so the scene has depth and
mood instead of flat objects in a navy void.

## Context

- 2026-12-25 visual audit + `Scenes/Boot.cs` `_Ready` environment block: solid
  **night-navy** background `(0.04, 0.05, 0.09)`, cool ambient
  `(0.35, 0.38, 0.45)`, a single **straight-down** `DirectionalLight3D`
  (energy 1.25 → N·L = 1 on every top face, zero shaping), SSAO radius 32
  (invisible at 64px tile scale), no glow, no fog, no deliberate tone map.
- GDD Appendix B pins Heartwood as "**Eternal Summer — warm amber light**";
  GDD §Art: "the Ashen is desaturated gray-ash with a single accent color
  (ember orange)" — an accent that needs glow to read.
- M3a-007-25d added shadows/SSAO but kept the night environment; the
  `AmbientCompensation = 1.5` hack in `View/GridRenderer.cs` exists only because
  the ambient/lighting rig was never tuned for the albedos.
- `tests/Bloomfall.Game.Tests` `GridContrastTests` pins lane-vs-base ≥ 8/255 —
  thresholds must be re-pinned deliberately, not silently.

## Acceptance criteria (draft — refined in step 1)

- [ ] `WorldEnvironment` in `Boot.cs` re-pinned: warm amber ambient light color
      + background (gradient/sky or warm color — record choice), tone mapping
      (AgX or Filmic) + exposure set explicitly, `Glow` enabled tuned so
      ember-orange accents bloom without washing the soil, fog enabled for depth.
- [ ] Key light **angled** (elevation ~50–60°, warm) plus a low straight-down
      fill: extruded box sides and contact shadows read; SSAO visible at tile
      scale (radius/energy re-tuned or replaced with baked AO in VIS-002 tiles).
- [ ] `GridRenderer.AmbientCompensation` hack removed or re-derived against the
      new rig (no double-brightening); marker colors (vent/root/heartwood) keep
      clear separation from soil under the new light.
- [ ] `GridContrastTests` thresholds re-pinned with rationale in the worklog;
      all contrast tests green under the new rig.
- [ ] QA evidence: GUI screenshots (day-light look, vent ember glow visible) in
      `PROGRESS/shared/VIS-003/evidence/`.
- [ ] `dotnet build BLOOMFALL.sln` + both test suites green; headless boot log
      contract (`Bloomfall sim tick`) unchanged.

## Constraints / notes

- View-layer only; sim determinism and `RunState` untouched.
- Keep the deferred ortho fit + picking math (`ViewMath`) intact — camera geometry
  is not re-pinned here (VIS story scope is light/env, not framing).
- Coordinate Heartwood amber hue with VIS-002's ground textures so map art and
  light agree (single warm anchor, cool night reserved for later maps/Long Night).