---
story-key: VIS-002-ground-tile-art
step: 4
subject: PROGRESS/stories/VIS-002-ground-tile-art/impl-plan.md + PROGRESS/stories/VIS-002-ground-tile-art/story.md + PROGRESS/stories/VIS-002-ground-tile-art/story-plan.md + PROGRESS/stories/VIS-002-ground-tile-art/story-evaluation.md + PROGRESS/stories/VIS-002-ground-tile-art/ux-spec.md
subject-revision: 1972911 + f6022522 + c96a3ce4 + 77c4fd4d + af715995 + 7b5cfc01
evaluated-at: 2026-12-27 00:35
---

# Implementation Plan Evaluation: VIS-002-ground-tile-art

## Verdict: APPROVED

## Checklist results

1. **Coverage — PASS.** Every AC maps to ≥1 cycle: AC 1 → cycle 1 (`GroundTextureTests` file-existence/tileable wrapped-edge proxy/mean-albedo + `SpriteRegistry_GroundPaths` + auto-covering `AssetImportGuardTests`); AC 2 → cycles 2+3 (`GridVariantTests` determinism/range/uses-all-variants/edge tiles + `GridRendererTextureTests` texture/grouping/uv_offset pins); AC 3 → cycle 4 (`BandHues_MultiplySeparable` + `LaneVsBase_Multiply_DeltaAtLeastEight` pure sim + `SoilTintViewTexturePins` + `TintAlpha` keep/re-pin contingency); AC 4 → cycle 5 (`RotTileView_UsesRotTexture_Guarded` + `RotLiftThreeKept` + untouched `RotDecalTests`); AC 5 → cycles 2/3/5 keep `GridMeshLayoutTests`/`GridFeatureLayoutTests` green with zero layout edits; AC 6 → explicitly mapped to step 6b manual QA (not a step-3 cycle — correct); AC 7 → cycle 6 full sweep + per-cycle verification blocks.

2. **TDD ordering — PASS.** Every cycle lists its failing tests before the minimal implementation. Cycle 6's pin (`GridRenderer_AmbientComment_MatchesBoot`) is a genuine RED test: the drift is real — GridRenderer.cs line 196 comment says ambient "(0.85,0.62,0.38)" while Boot.cs line 251 ships `AmbientLightColor = new Color(0.75f, 0.62f, 0.38f)` (verified). Each cycle ends with the full Game suite green, so the suite stays green between cycles.

3. **Realism — PASS.** All referenced files verified to exist: `View/GridRenderer.cs` (with `BuildLayout`, `MarkerFor`, `GridMeshLayout` static class, `TileColor`/`LaneColor`/`VentColor`/`RootNodeColor`/`HeartwoodColor`/`VoidColor` consts, `AmbientCompensation = 1.0f`, `SeamGap = 8f`, `ExtrusionDepth = 16`, fat AABB (−64,−80,−64)), `View/SoilTintView.cs` (`TintAlpha = 0.5f`, `TintLift = 2f`, `_lastBand` cached gate), `View/RotTileView.cs` (`RotColor`, `RotLift = 3f`, pooled `_quads`/`_material`), `View/SpriteTextures.cs` (guarded null-on-miss `ResourceLoader.Exists` cache), `View/SpriteRegistry.cs`, `Ui/HudModel.cs` (`SoilHues` line 164), `Scenes/Boot.cs`. Test patterns verified: `GridContrastTests` regex-parses `TintAlpha = <num>f`, all six albedo consts, `AmbientCompensation ≤ 1.0`, `SeamGap ≥ 8f` + `TileSizePx - SeamGap` consumption; `SpriteCutoutTests` has the pure-C# PNG RGBA decoder; `GridMeshLayoutTests` uses `MapGridLoader.Load(data/maps/heartwood.json)`; `RotDecalTests.Projection_OneDecalPerTile`/`RotDecals_SimDriven_AgedCorpsePile` and `SoilTintTests.Band1_Hue_NotEmberWarm_BUG07` exist; `AssetImportGuardTests` pins the exact `.import` conventions. `data/maps/heartwood.json`, `art_prompts/15_map_objects.md`, `art_prompts/19_fertility_gamble.md`, `tools/sprite_cut/cut.py` all exist. `res/sprites/ground/` and `res/shaders/` are correctly identified as new. Albedo anchors in the mean-albedo test match the C# consts (TileColor (0.13,0.16,0.12) = #21291F, Lane (0.34,0.26,0.16) = #574229, Vent = #381F14, RootNode = #428C47, Heartwood = #4DB842 — all verified). Verification commands are the repo-standard build + both suites (`tests/Bloomfall.Game.Tests` is required by AC 7 and the story's test strategy; the skill's default Sim.Tests suite is also run at cycle 6).

4. **Boundaries — PASS.** `Bloomfall.Sim`/`RunState`/`data/` untouched (read-only view projections, ARCHITECTURE §9); band hues are view constants (`HudModel.SoilHues`, GDD pins no colors per M3a-002 Q5) and ground textures are view assets under `res/sprites/ground/`, not `data/` JSON; Godot API stays in the view classes with the variant assignment mandated into the pure `GridMeshLayout` core; no new sim systems, so no `Run.cs` wiring (Boot.cs only if view wiring changes — per story scope).

5. **Determinism — PASS.** Variant assignment is a pure integer mix of tile coords (`+ × %`, no transcendentals, no RNG state, no unseeded `System.Random`); `VariantFor_Deterministic` pins same-tile-same-variant; `RunState` untouched and remains serializable.

6. **Size — PASS.** One cohesive full-lane view art pass (5 kind textures + rot patch, MultiMesh texture rework, tint multiply rework, rot texture, variant core, bible §3 update) — committable as a single PR on `sdlc/VIS-002-ground-tile-art`; out-of-scope list (sim, data, VIS-003 rig consumption, entity sprites, HUD, juice) keeps it bounded.

## Notes for step 5 (split mode — 6 cycles > 3)

- **Worker dispatch:** cycles 1, 3 and 5 are asset/shader cycles (PNG authoring under `res/sprites/ground/` + `tools/` generator, `ground_uv.gdshader`, `AlbedoTexture` wiring) → dispatch `sdlc-tech-artist` (role=art: `src/Bloomfall.Game` view side + `tools/` only, never tests/Sim/data). Cycle 1 additionally needs the RED test writer for `GroundTextureTests` (tests/ is role=test territory) — the orchestrator should run test-implementer (RED) and tech-artist (assets) within that cycle. Cycles 2 and 4 are pure-test + code cycles (role=test / role=code); cycle 6 is the finish/verification cycle (role=finish).
- **Cycle 4 is the riskiest for packing:** it mixes pure math tests (`BandSeparationTests`), Godot view code (`SoilTintView` Multiply), and a same-cycle contingency re-pin of `HudModel.SoilHues` + possibly `SoilTintTests.Band1_Hue_NotEmberWarm_BUG07` and `GridContrastTests` lane-vs-base. The contingency path is well-scoped (AC 3 explicitly allows it, worklog rationale required) but the code implementer must be told the re-pin is in-scope same-cycle if the separation test fails.
- **Const-coupling reminders (already honored by the plan, keep them):** `TintAlpha = 0.5f` stays parseable (cycle 4 keeps it); GridRenderer albedo consts stay parseable (cycle 3 textures are additive); `AmbientCompensation` stays ≤ 1.0.
- **BoxMesh UV side-wrap** is flagged with an accept-or-per-face fallback; grade at 6b/6c, not a step-5 blocker.
- **Heartwood amber** is GUI-verifiable only (lit albedo ≠ hex) — cycle 6's headless smoke plus 6b two-band evidence covers it.