---
story-key: VIS-002-ground-tile-art
step: 1
subject: PROGRESS/stories/VIS-002-ground-tile-art/story.md
subject-revision: 1972911 + f6022522
produced-at: 2026-12-27 00:13
---

# Story Plan: VIS-002-ground-tile-art

## Restated story

The 24×16 Heartwood map currently renders as flat solid-albedo extruded boxes
(`View/GridRenderer.cs`) washed by a single map-wide alpha-0.5 soil-tint quad
(`View/SoilTintView.cs`, band hue `#b0a18c`), so the whole battlefield reads as
one untextured muddy parallelogram and base/lane/root contrast disappears. This
story ships painterly per-tile ground art: seamless albedo textures for the five
ground kinds with per-tile variation, a soil tint that preserves band
readability instead of washing the map, and a textured rot decal — all as
read-only view-layer projections over the untouched sim.

## Acceptance criteria

1. **Ground textures shipped.** Seamless painterly albedo textures for all five
   ground kinds (Base, Lane, Vent, RootNode, Heartwood) exist under
   `src/Bloomfall.Game/res/sprites/ground/` (view assets, not `data/` JSON),
   tileable at 64 px source or 128 px, style-matched to the existing entity
   sheets (`res/sprites/enemies/`, `res/sprites/frames/`). Loaded through a
   guarded null-on-miss texture cache (SpriteTextures pattern) so headless boot
   never crashes on a missing file.
2. **Textured MultiMeshes with per-tile variation.** The ground MultiMeshes use
   the textures, and the 384 tiles do not read as one repeated stamp. The
   variation mechanism (per-instance UV offset/flip via shader, 4 variant
   MultiMesh sets, or equivalent) is chosen and recorded in the worklog;
   instance-color jitter is excluded — Godot 4.8 ignores instance colors in
   Transform3D draws (M3a-007 pin). Variant assignment must be deterministic
   and live in a pure, headless-testable core function (ViewMath/GridMeshLayout
   pattern). Heartwood texture reads as the warm amber anchor (GDD Appendix B)
   consistent with VIS-003's shipped warm Eternal-Summer rig.
3. **Soil tint preserves band readability (§15).** The tint becomes a
   multiply/overlay-style layer (not a flat alpha wash) such that each
   fertility band's hue from `HudModel.SoilHues` / `data/fertility.json` is
   still clearly distinguishable on screen and base/lane/root contrast survives.
   Either keep the QA lane-vs-base ≥ 8/255 delta convention or deliberately
   re-pin `tests/Bloomfall.Game.Tests/GridContrastTests.cs` with rationale in
   the worklog. The cached-band re-tint gate (redraw only on band change) is
   preserved.
4. **Textured rot decals.** `View/RotTileView.cs` rot decals use an organic rot
   patch texture (shipped under `res/sprites/ground/`), still pooled quads on
   the existing +3 lift layer; `RotDecalLayout.Projection` dedup/order behavior
   unchanged.
5. **Pure-core coverage.** `GridMeshLayout.Build` behavior is unchanged —
   existing `GridMeshLayoutTests` / `GridFeatureLayoutTests` stay green with no
   edits to the layout logic. New variant-assignment logic has headless xunit
   tests in `tests/Bloomfall.Game.Tests` (no Node3D instantiation).
6. **QA evidence.** GUI screenshots at two distinct fertility bands (e.g. band 0
   safe vs band ≥3 rot-armed) in `PROGRESS/shared/VIS-002/evidence/` showing
   textured ground + readable band tint, produced via the stale-assembly
   checklist (SyncData → build → restart Godot editor → run).
7. **Build + tests green.** `dotnet build BLOOMFALL.sln` succeeds and both test
   suites (`tests/Bloomfall.Sim.Tests`, `tests/Bloomfall.Game.Tests`) pass.

## Scope

**In:**
- `src/Bloomfall.Game/res/sprites/ground/` — new texture assets (5 kinds ×
  variants, rot patch).
- `src/Bloomfall.Game/View/GridRenderer.cs` — albedo → textured MultiMeshes,
  variant assignment wiring, AmbientCompensation re-check against new albedos.
- `src/Bloomfall.Game/View/SoilTintView.cs` — tint layering rework (multiply/
  overlay, contrast-preserving).
- `src/Bloomfall.Game/View/RotTileView.cs` — solid `RotColor` → rot texture.
- Ground texture loading: extend `SpriteTextures`/`SpriteRegistry` (or a small
  `GroundTextures` sibling) with `res://res/sprites/ground/…` paths.
- `src/Bloomfall.Game/Scenes/Boot.cs` only if view wiring changes.
- `tests/Bloomfall.Game.Tests/` — new variant/layout tests; deliberate
  `GridContrastTests` re-pin if AC 3 forces it.
- `VISUAL_UX_BIBLE.md` §3 palette table update after implementation (code wins;
  bible gets updated per AGENTS.md rule).

**Out:**
- `Bloomfall.Sim` / `RunState` — zero changes (tint/rot/ground stay read-only
  projections, ARCHITECTURE §9).
- `data/` JSON (fertility.json bands, map JSON) — untouched.
- GDD numbers, fertility band thresholds, rot bloom 0.6 — untouched.
- Environment/lighting (VIS-003, already done/merged PR #26) — consumed, not
  re-pinned; only coordination with its warm rig.
- Entity sprites (VIS-001, done), HUD bark theme (VIS-005), juice (VIS-004).

## Touchpoints

- `src/Bloomfall.Game/res/sprites/ground/` — new: ground kind textures + rot patch.
- `src/Bloomfall.Game/View/GridRenderer.cs` — MultiMesh ground builder (pure
  `GridFeatureLayout`/`GridMeshLayout` core lives in this file).
- `src/Bloomfall.Game/View/SoilTintView.cs` — map-wide tint quad, `TintAlpha`
  const parsed by GridContrastTests.
- `src/Bloomfall.Game/View/RotTileView.cs` — pooled rot quads, `RotColor`,
  `RotLift = 3`.
- `src/Bloomfall.Game/View/SpriteTextures.cs` / `SpriteRegistry.cs` — guarded
  texture cache + `res://` path strings.
- `src/Bloomfall.Game/Ui/HudModel.cs` — `SoilHues` / `SoilTintFor` band mapping
  (likely unchanged; consumed, not modified unless AC 3 needs a hue tweak).
- `src/Bloomfall.Game/Scenes/Boot.cs` — view wiring, only if needed.
- `tests/Bloomfall.Game.Tests/` — `GridMeshLayoutTests.cs`,
  `GridFeatureLayoutTests.cs` (must stay green), `GridContrastTests.cs`
  (possible deliberate re-pin), new variant-assignment tests.
- `PROGRESS/shared/VIS-002/evidence/` — QA screenshots (step 6b).
- `VISUAL_UX_BIBLE.md` — §3 palette table post-implementation update.

## Dependencies & constraints

- **depends-on: []** — no unmet story dependencies. VIS-003 (environment re-pin,
  warm amber Eternal-Summer rig) is already `done`/merged (PR #26), so the
  Heartwood amber coordination constraint is satisfiable against shipped code,
  not a future story.
- GDD §15: "Fertility readability → must be a giant visible soil-color meter,
  not a hidden number" — the tint rework must not regress this.
- GDD §7.1 / `data/fertility.json`: 5 bands (0–0.2 … 0.8–1.0), rot bloom at
  0.6; band hues live in `HudModel.SoilHues` (view constants; GDD pins no
  colors — M3a-002 Q5).
- GDD Appendix B: Heartwood = "inner trunk, warm amber", Eternal Summer.
- GDD §12 art direction: painterly, high-contrast; organisms warm/saturated.
- ARCHITECTURE §2 (line ~228): "flat tile grid rendered via MultiMesh/
  instanced quads **with the painterly tile art**" — this story delivers that
  promise; §2 (line ~282): "MultiMesh for ground, no per-frame string lookups
  or allocations in ViewSync".
- ARCHITECTURE §9 (via M0-003/M3a-002 pins): views are thin read-only
  projections over RunState; Godot API stays in view classes, pure logic in
  testable cores.
- Determinism: variant assignment must be a pure function of tile coords
  (no unseeded RNG; sim untouched anyway).
- Godot 4.8 MultiMesh pins (M3a-007 / VISUAL_UX_BIBLE §2): `UseColors` only
  while `InstanceCount == 0`; instance colors ignored in Transform3D draws;
  unshaded MaterialOverride on MultiMeshInstance3D draws nothing; fat custom
  AABB (min (−64,−80,−64), size (1664,144,1152)) required or frustum culls
  mid-map; `TransformFormat` defaults to Transform2D.
- Z-layer plan (Risk 8) unchanged: ground boxes y ∈ [−16, 0], markers +1, tint
  +2 (`TintLift`), rot +3 (`RotLift`); `ExtrusionDepth = 16`, 64 px pitch.
- `GridContrastTests` parses the literal `TintAlpha = <num>f` const out of
  `SoilTintView.cs` — if AC 3 removes/renames it, the test must be updated in
  the same cycle.
- Assets: 64 px-source or tileable 128 px textures, no external asset-pipeline
  deps; must pass `AssetImportGuardTests` conventions if it constrains them.

## Risks & open questions

- **Tint-vs-contrast tension:** a multiply/overlay tint that keeps band hues
  distinguishable may still crush lane-vs-base delta below 8/255; if so,
  GridContrastTests gets a deliberate re-pin with measured GUI evidence
  (the AC explicitly allows this). Record whichever path in the worklog.
- **Texture authoring without an asset pipeline:** textures must be generated/
  authored in-repo (procedural or hand-made PNGs committed under
  `res/sprites/ground/`); seamlessness must be verified visually in step 6b.
- **Heartwood amber vs VIS-003 rig:** the Heartwood ground texture must read
  warm amber under the already-shipped warm ambient/key light; verify in GUI
  evidence, not just hex values (lit albedo ≠ displayed color).
- **Bible drift:** VISUAL_UX_BIBLE §3 palette table lists the old solid albedos;
  after this story lands, update the bible (code wins per AGENTS.md).
- **GridContrastTests const parsing** is a hidden coupling — any SoilTintView
  refactor that drops `TintAlpha` breaks a test silently at compile-adjacent
  level; step 3 must schedule it.
- No dependency-ordering issues (depends-on empty; VIS-003 done).

## Suggested test strategy

- **Project:** `tests/Bloomfall.Game.Tests` (xunit, headless; Node2D/scene-tree
  code crashes headless — keep new logic pure per ViewMath/GridMeshLayout
  pattern). `tests/Bloomfall.Sim.Tests` must simply stay green (sim untouched).
- **New pure tests:** variant-assignment function (deterministic: same tile →
  same variant across runs; covers all 384 golden-map tiles; variant indices in
  range; edge tiles included).
- **Existing tests to keep green:** `GridMeshLayoutTests`,
  `GridFeatureLayoutTests` (behavior unchanged), `AssetImportGuardTests`,
  `HudModelTests`/`BandMarkerTests` (band mapping untouched).
- **Possible re-pin:** `GridContrastTests` (TintAlpha const parse + lane-vs-base
  ≥ 8/255) — only if AC 3's multiply/overlay layer changes the const or the
  measured delta; rationale in worklog.
- **GUI/manual (step 6b):** two-fertility-band screenshots in
  `PROGRESS/shared/VIS-002/evidence/`, stale-assembly checklist; headless smoke
  run for boot/SCRIPT ERROR check.