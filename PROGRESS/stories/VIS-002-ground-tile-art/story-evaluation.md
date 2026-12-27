---
story-key: VIS-002-ground-tile-art
step: 2
subject: PROGRESS/stories/VIS-002-ground-tile-art/story.md + PROGRESS/stories/VIS-002-ground-tile-art/story-plan.md + PROGRESS/stories/VIS-002-ground-tile-art/ux-spec.md
subject-revision: 1972911 + f6022522 + c96a3ce4 + af715995
evaluated-at: 2026-12-27 00:23
---

# Story Evaluation: VIS-002-ground-tile-art

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md (context, draft ACs, constraints/notes), story-plan.md (restated story, 7 refined ACs, scope in/out, touchpoints, dependencies & constraints, risks & open questions, test strategy), brief.md (GDD/ARCHITECTURE excerpts, knowledge filter, visual digest) and ux-spec.md (readability budget, input affordances, motion/freeze envelope, art pins, testable hooks) are all present and mutually consistent.

2. **Testability — PASS.** Every AC maps to a headless test or an explicit GUI check: AC 1 → texture-existence/tileability test (ux-spec hook 4: wrapped-edge seamless proxy via headless `Image` load) + `AssetImportGuardTests` conventions; AC 2 → new pure variant-assignment test (determinism, all 384 golden tiles, index range, edge tiles); AC 3 → `GridContrastTests` keep-or-deliberate-re-pin with worklog rationale + two-band GUI evidence; AC 4 → `RotDecalLayout.Projection` unchanged (RotDecalTests) + rot texture shipped; AC 5 → `GridMeshLayoutTests`/`GridFeatureLayoutTests` green with no logic edits; AC 6 → screenshots at two fertility bands in `PROGRESS/shared/VIS-002/evidence/` via the stale-assembly checklist; AC 7 → `dotnet build` + both suites.

3. **GDD alignment — PASS.** §15 line 289 quote verified verbatim ("giant visible soil-color meter, not a hidden number"); Appendix B line 409 Heartwood "inner trunk, warm amber light … Eternal Summer" verified; `data/fertility.json` bands and `rot_bloom_threshold: 0.6` / `starting_fertility: 0.2` match the brief; band hues correctly treated as view constants (`HudModel.SoilHues` verified at HudModel.cs line 164; GDD pins no colors per M3a-002 Q5); §12 art direction quoted via VISUAL_UX_BIBLE §3. No CONSISTENCY_AUDIT.md resolutions touch ground art.

4. **Architecture alignment — PASS.** Sim/`RunState`/`data/` untouched (read-only view projections, ARCHITECTURE §9); Godot API stays in view classes (GridRenderer/SoilTintView/RotTileView), variant assignment mandated into a pure headless-testable core (GridMeshLayout pattern); MultiMesh ground per ARCHITECTURE §2 ("painterly tile art" — this story delivers that promise) and §2's no-per-frame-allocation pin (static build confirmed in GridRenderer.Setup); `SpriteTextures` guarded null-on-miss cache verified as the loading pattern. Verified against source: `ExtrusionDepth = 16`, `SeamGap = 8`, `AmbientCompensation = 1.0`, `TintAlpha = 0.5f`, `TintLift = 2`, `RotLift = 3`, fat AABB (−64,−80,−64)/(1664,144,1152) all match the brief/ux-spec pins.

5. **Scope — PASS.** One cohesive full-lane view art pass: 5 kind textures + rot patch under a new `res/sprites/ground/` (confirmed not yet existing), texture wiring in GridRenderer, tint layering rework in SoilTintView, rot texture in RotTileView, variant tests, bible §3 palette update post-impl. Full lane justified by WP-6 (>2 source files). Entity sprites (VIS-001), HUD (VIS-005), juice (VIS-004) and the already-shipped VIS-003 rig (state: done, PR #26 — verified) are explicitly out/consumed; no hidden mega-features.

6. **Determinism — PASS.** Variant assignment is required to be a pure function of tile coords (no RNG involved at all; sim untouched), same tile → same variant across runs; no unseeded `System.Random` anywhere in the plan.

## Notes for implementer

- **GridContrastTests const-parsing coupling is real and already flagged:** `TintAlpha = <num>f` in SoilTintView.cs is regex-parsed by `SoilTint_TintAlpha_AtLeastHalf` (≥ 0.5), and the albedo text pins (Lane R−Tile ≥ 0.20/G ≥ 0.09; Vent R ∈ [0.18,0.26] & ≥ 1.5×Tile; Heartwood G/R ≥ 2.3; RootNode G/R ≥ 2.0; Void lum ≤ 0.5×Tile; `AmbientCompensation ≤ 1.0`; `SeamGap ≥ 8f` + `TileSizePx - SeamGap` consumption) are parsed from GridRenderer.cs. Keep the C# albedo consts parseable (textures additive over them) or re-pin deliberately in the same cycle with measured GUI evidence — the AC explicitly allows either path.
- **Bands 1/3/4 (#6e7a30/#3e6b1f/#1e7a3c) are all green-leaning** — the ux-spec's biggest readability risk; under a multiply/overlay tint on *textured* ground, separation must come from hue+luminance. 6c grades this from the two-band evidence.
- **AmbientCompensation re-check:** plan lists it in scope; the test pin caps it at ≤ 1.0, so any re-derivation against new textured albedos must stay ≤ 1.0 or update the test same cycle.
- **Minor code-comment drift (non-blocking):** GridRenderer.cs's VIS-003 comment says ambient "(0.85,0.62,0.38)" while Boot.cs line 251 actually ships `AmbientLightColor = (0.75,0.62,0.38)` — the ux-spec digest matches Boot.cs. Fix the comment opportunistically; do not let it become a third source of truth.
- **Worklog hash note:** dispatch-time story.md sha `f6022522` ≠ re-verified `241ce0eb` at HEAD 1972911; header copies dispatch values per the skill's supply rule (story.md content matches the dispatch description).
- **Texture authoring:** no ground concept sheet exists — author procedural/hand-made PNGs in-repo (style per art_prompts/15 + 19, verified present: "Rot Tile (purple-black toxic soil patch with veins)" etc.); `.import` pins lossless/no-mipmaps/fix-alpha-border per AssetImportGuardTests; verify tileability headless (wrapped-edge proxy) and Heartwood amber in GUI under the VIS-003 rig (lit albedo ≠ hex).